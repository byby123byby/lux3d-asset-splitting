#!/usr/bin/env python3
"""Reassemble and verify one ALLEY macOS runtime using Python 3 only."""
import argparse
import hashlib
import json
from pathlib import Path


def digest(path):
    h = hashlib.sha256()
    with path.open('rb') as source:
        for block in iter(lambda: source.read(8 * 1024 * 1024), b''):
            h.update(block)
    return h.hexdigest()


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('version', choices=['full', 'lite'])
    args = parser.parse_args()
    root = Path(__file__).resolve().parent
    manifest = json.loads((root / 'runtime-manifest.json').read_text())
    archive = next(a for a in manifest['archives'] if a['key'] == args.version)
    output = root / archive['file']
    if output.exists():
        if output.stat().st_size == archive['bytes'] and digest(output) == archive['sha256']:
            print('Already verified:', output.name)
            return
        raise SystemExit('Existing archive failed verification; move it aside before retrying: ' + output.name)
    missing = [p['file'] for p in archive['parts'] if not (root / p['file']).is_file()]
    if missing:
        raise SystemExit('Missing parts:\n' + '\n'.join(missing))
    temporary = output.with_name(output.name + '.assembling')
    if temporary.exists():
        raise SystemExit('Move aside the previous incomplete file before retrying: ' + temporary.name)
    archive_hash = hashlib.sha256()
    with temporary.open('xb') as target:
        for part in archive['parts']:
            source_path = root / part['file']
            part_hash = hashlib.sha256()
            count = 0
            with source_path.open('rb') as source:
                for block in iter(lambda: source.read(8 * 1024 * 1024), b''):
                    count += len(block)
                    part_hash.update(block)
                    archive_hash.update(block)
                    target.write(block)
            if count != part['bytes'] or part_hash.hexdigest() != part['sha256']:
                raise SystemExit('Corrupt part; download it again: ' + part['file'])
            print('Verified:', part['file'], flush=True)
    if temporary.stat().st_size != archive['bytes'] or archive_hash.hexdigest() != archive['sha256']:
        raise SystemExit('Archive verification failed; output remains .assembling')
    temporary.rename(output)
    print('SHA-256 verified:', output.name)
    print('Extract on Mac: tar -xzf "' + output.name + '"')
    print('Open the complete ' + archive['app'] + ' bundle after extraction.')


if __name__ == '__main__':
    main()
