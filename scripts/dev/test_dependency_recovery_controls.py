import json
import io
import unittest
from unittest.mock import MagicMock, patch
import test_dependency_recovery as drill


class FaultDrillControls(unittest.TestCase):
    def test_inflight_evidence_cannot_be_taken_from_an_empty_or_terminal_batch(self):
        for summary in [{}, {'total':100,'active':0}, {'total':0,'active':1}]:
            with self.assertRaises(AssertionError):
                drill.require_inflight(summary)
        drill.require_inflight({'total':100,'active':1})

    def test_trusted_https_loopback_is_supported_without_allowing_remote_origins(self):
        for url in ['http://localhost:5000', 'https://127.0.0.1:5319']:
            drill.require_loopback_origin(url)
        for url in ['https://example.org', 'https://user@localhost', 'https://:secret@localhost',
                    'https://localhost/path', 'https://localhost?token=x', 'ftp://localhost']:
            with self.assertRaises(ValueError):
                drill.require_loopback_origin(url)

    def test_redis_certificate_name_cannot_retarget_the_owned_container(self):
        state={'NetworkSettings': {'Ports': {'6379/tcp': [
            {'HostIp': '127.0.0.1', 'HostPort': '12345'}]}},
            'Config': {'Env': ['REDISCLI_AUTH=fixture-only-password']}}
        raw, secured, context=MagicMock(),MagicMock(),MagicMock()
        raw.__enter__.return_value=raw
        secured.__enter__.return_value=secured
        secured.makefile.return_value=io.BytesIO(b'+OK\r\n+PONG\r\n')
        context.wrap_socket.return_value=secured
        with patch.object(drill.socket,'create_connection',return_value=raw) as dial, \
             patch.object(drill.ssl,'create_default_context',return_value=context) as trust:
            self.assertEqual('+PONG',drill.redis_command(state,'public-ca.pem','shared-redis','PING'))
        dial.assert_called_once_with(('127.0.0.1',12345),timeout=15)
        trust.assert_called_once_with(cafile='public-ca.pem')
        context.wrap_socket.assert_called_once_with(raw,server_hostname='shared-redis')
        raw.sendall.assert_not_called()

    def test_redis_refuses_unpublished_or_non_loopback_fixture_ports(self):
        for ports in [None, [{'HostIp':'0.0.0.0','HostPort':'12345'}],
                      [{'HostIp':'example.org','HostPort':'12345'}]]:
            state={'NetworkSettings':{'Ports':{'6379/tcp':ports}}}
            with self.assertRaises(ValueError):
                drill.redis_command(state,None,'redis','PING')

    def test_redis_errors_and_truncated_replies_cannot_be_reported_as_success(self):
        state={'NetworkSettings':{'Ports':{'6379/tcp':[
            {'HostIp':'127.0.0.1','HostPort':'12345'}]}},'Config':{'Env':[]}}
        for reply in [b'-ERR fixture-only-sensitive-detail\r\n',b'+OK',b'+OK'+b'x'*4096+b'\r\n']:
            connection=MagicMock()
            connection.__enter__.return_value=connection
            connection.makefile.return_value=io.BytesIO(reply)
            with patch.object(drill.socket,'create_connection',return_value=connection):
                with self.assertRaises(RuntimeError) as error:
                    drill.redis_command(state,None,'redis','PING')
            self.assertNotIn('fixture-only-sensitive-detail',str(error.exception))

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
