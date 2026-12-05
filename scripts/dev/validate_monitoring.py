"""Validate operator-provided HTTPS monitoring delivery settings without sending alerts or printing secrets."""
import argparse
from pathlib import Path
import ssl
from urllib.parse import urlsplit


def validate_settings(url_file: Path, token_file: Path, ca_file: Path) -> None:
    try:
        url = url_file.read_text(encoding='utf-8').strip()
        token = token_file.read_text(encoding='utf-8').strip()
        parsed = urlsplit(url)
        if parsed.scheme != 'https' or not parsed.hostname or parsed.username is not None or parsed.password is not None or parsed.fragment or any(ord(c) < 33 for c in url):
            raise ValueError('Monitoring receiver must be an HTTPS URL without embedded credentials or control characters')
        if not token or any(ord(c) < 33 or ord(c) > 126 for c in token):
            raise ValueError('Monitoring bearer file must contain one nonempty printable token')
        ssl.create_default_context(cafile=str(ca_file))
    except (OSError, ssl.SSLError) as exc:
        raise ValueError('Monitoring private files or CA are missing/invalid; no insecure fallback is allowed') from exc


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--url-file', type=Path, required=True)
    parser.add_argument('--token-file', type=Path, required=True)
    parser.add_argument('--ca-file', type=Path, required=True)
    args = parser.parse_args()
    try: validate_settings(args.url_file, args.token_file, args.ca_file)
    except ValueError as exc: parser.exit(1, str(exc)+'\n')
    print('PASS: HTTPS monitoring URL, bearer file and CA configuration; delivery still requires a receiver receipt')


if __name__ == '__main__': main()
