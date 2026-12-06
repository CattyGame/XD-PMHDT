"""A failed optional CNN install must never yield a successful image layer."""
import os
from pathlib import Path
import re
import shutil
import subprocess
import unittest


class CnnInstallRecipeTests(unittest.TestCase):
    @unittest.skipUnless(shutil.which('sh'), 'requires a POSIX shell')
    def test_failed_torch_install_fails_the_layer(self):
        recipe = Path(os.getenv('AURA_TEST_DOCKERFILE', Path(__file__).resolve().parents[1] / 'Dockerfile')).read_text()
        block = re.search(r'RUN if \[ "\$INSTALL_RESEARCH_CNN".*?\bfi', recipe, re.S).group()[4:]
        script = 'pip() { case "$*" in *requirements-cnn.txt*) return 81;; *) return 0;; esac; };\n' + block.replace('\\\n', '')
        result = subprocess.run(['sh', '-c', script], env={**os.environ, 'INSTALL_RESEARCH_CNN': 'true'}, capture_output=True)
        self.assertNotEqual(result.returncode, 0, 'CNN download failure was masked by a later successful pip command')


if __name__ == '__main__':
    unittest.main()
