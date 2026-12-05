import ssl
from pathlib import Path
import tempfile
import unittest

import validate_monitoring as monitoring


class MonitoringSettingsTests(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory(); self.addCleanup(self.temp.cleanup)
        self.root = Path(self.temp.name)
        self.url = self.root/'url'; self.token = self.root/'token'; self.ca = self.root/'ca.pem'
        self.url.write_text('https://alerts.fixture.invalid/aura\n')
        self.token.write_text('opaque-fixture-bearer-token\n')
        certificates = ssl.create_default_context().get_ca_certs(binary_form=True)
        self.assertTrue(certificates, 'OS CA store required for this configuration-validation fixture')
        self.ca.write_text(ssl.DER_cert_to_PEM_cert(certificates[0]))

    def test_https_authenticated_receiver_accepts_valid_ca_without_disclosing_credentials(self):
        self.assertIsNone(monitoring.validate_settings(self.url, self.token, self.ca))

    def test_plaintext_embedded_credentials_and_invalid_urls_are_rejected(self):
        for value in ['http://alerts/aura', 'https://user:password@alerts/aura', 'https://', 'https://alerts/aura\r\ninjected']:
            with self.subTest(value=value):
                self.url.write_text(value)
                with self.assertRaises(ValueError): monitoring.validate_settings(self.url, self.token, self.ca)

    def test_empty_header_injection_and_invalid_ca_are_rejected(self):
        for token in ['', '  ', 'token\nX-Injected: yes']:
            self.token.write_text(token)
            with self.assertRaises(ValueError): monitoring.validate_settings(self.url, self.token, self.ca)
        self.token.write_text('valid-token'); self.ca.write_text('not a certificate')
        with self.assertRaises(ValueError): monitoring.validate_settings(self.url, self.token, self.ca)

    def test_missing_private_material_does_not_fall_back_to_plaintext_or_defaults(self):
        self.token.unlink()
        with self.assertRaises(ValueError): monitoring.validate_settings(self.url, self.token, self.ca)


if __name__ == '__main__': unittest.main()
