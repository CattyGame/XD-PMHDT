"""Exercise the actual simulator CLI without contacting a camera ingress."""
import subprocess
import sys
import tempfile
from pathlib import Path
import unittest


SCRIPT = Path(__file__).resolve().parents[2] / "src/ai-core/scripts/simulate_camera_nifi.py"


class CameraSimulatorTests(unittest.TestCase):
    def invoke(self, *args):
        with tempfile.TemporaryDirectory() as directory:
            image = Path(directory) / "camera.jpg"
            image.write_bytes(b"\xff\xd8\xffTEST")
            return subprocess.run([sys.executable, str(SCRIPT), "--image", str(image), *args],
                                  capture_output=True, text=True, encoding="utf-8")

    def test_single_valid_case_is_dry_run_without_negative_test_traffic(self):
        result = self.invoke("--case", "ValidFundus")
        self.assertEqual(0, result.returncode, result.stderr)
        self.assertIn("[ValidFundus]", result.stdout)
        self.assertNotIn("[InvalidJSON]", result.stdout)
        self.assertIn("Prepared 1 cases. No requests were sent.", result.stdout)

    def test_default_keeps_full_suite_and_unknown_case_is_rejected(self):
        result = self.invoke()
        self.assertEqual(0, result.returncode, result.stderr)
        self.assertIn("Prepared 7 cases. No requests were sent.", result.stdout)
        self.assertIn("[InvalidJSON]", result.stdout)
        self.assertEqual(2, self.invoke("--case", "Typo").returncode)

    def test_selected_case_still_requires_https_and_real_camera_credentials(self):
        result = self.invoke("--case", "ValidFundus", "--live", "--url", "http://localhost:8444/ingest/camera")
        self.assertEqual(2, result.returncode)
        self.assertIn("requires an HTTPS URL", result.stderr)
        result = self.invoke("--case", "ValidFundus", "--live")
        self.assertEqual(2, result.returncode)
        self.assertIn("requires the registered --tenant-id", result.stderr)


if __name__ == "__main__":
    unittest.main()
