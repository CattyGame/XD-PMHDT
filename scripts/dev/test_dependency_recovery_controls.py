import json
import unittest
import test_dependency_recovery as drill


class FaultDrillControls(unittest.TestCase):
    def test_tls_loopback_is_supported_but_external_credentials_paths_and_fragments_are_rejected(self):
        self.assertEqual('https',drill.fixture_origin('https://127.0.0.1:5319').scheme)
        self.assertEqual('http',drill.fixture_origin('http://localhost:5319').scheme)
        for url in ['https://example.com','https://user:pass@localhost','https://localhost/a','https://localhost/#fragment','https://localhost/?token=x','ftp://localhost']:
            with self.assertRaises(ValueError):drill.fixture_origin(url)

    def test_new_fixture_key_is_explicit_and_does_not_accept_another_key(self):
        inspect=lambda _:json.dumps([{'Id':'immutable','Config':{'Labels':{'aura.fixture':'owned-test'}}}])
        with self.assertRaises(ValueError):drill.require_fixture('chosen','owned-test',inspect)
        self.assertEqual('immutable',drill.require_fixture('chosen','owned-test',inspect,'aura.fixture'))

    def test_tls_redis_password_is_only_forwarded_by_environment(self):
        from unittest.mock import patch
        with patch.dict(drill.os.environ,{'REDISCLI_AUTH':'TEST_ONLY_NOT_A_REAL_CREDENTIAL'},clear=True):
            command=drill.redis_command('owned','/run/aura-tls/ca.crt')
        self.assertIn('--tls',command)
        self.assertIn('/run/aura-tls/ca.crt',command)
        self.assertIn('REDISCLI_AUTH',command)
        self.assertNotIn('TEST_ONLY_NOT_A_REAL_CREDENTIAL',' '.join(command))

    def test_shared_or_unlabelled_containers_are_rejected_before_mutation(self):
        for label in [None,'shared-environment']:
            def inspect(command):
                self.assertEqual(['docker','inspect','chosen'],command)
                return json.dumps([{'Id':'id','Config':{'Labels':{'aura.acceptance':label}}}])
            with self.assertRaises(ValueError):drill.require_fixture('chosen','owned-test',inspect)

    def test_exact_owned_label_resolves_immutable_container_id(self):
        self.assertEqual('immutable',drill.require_fixture('chosen','owned-test',lambda _:json.dumps([
            {'Id':'immutable','Config':{'Labels':{'aura.acceptance':'owned-test'}}}])))


if __name__=='__main__':unittest.main()
