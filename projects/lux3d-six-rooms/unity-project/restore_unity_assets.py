#!/usr/bin/env python3
"""Restore the large Unity assets from verified GitHub Release parts."""
from pathlib import Path, PurePosixPath
import argparse
import hashlib
import json
import os
import shutil
import tarfile


def sha256(path):
    digest = hashlib.sha256()
    with path.open('rb') as stream:
        for chunk in iter(lambda: stream.read(4 * 1024 * 1024), b''):
            digest.update(chunk)
    return digest.hexdigest()


def matches(path, entry):
    return path.is_file() and path.stat().st_size == entry['bytes'] and sha256(path) == entry['sha256']


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('downloads', type=Path, help='Folder containing all ALLEY-UnityAssets.tar.gz.part-* files')
    args = parser.parse_args()
    project = Path(__file__).resolve().parent
    manifest = json.loads((project / 'source-assets-manifest.json').read_text())
    archive = args.downloads / manifest['archive']['file']
    if archive.exists() and not matches(archive, manifest['archive']):
        raise SystemExit(f'Existing archive has the wrong hash: {archive}. Move it aside before retrying.')
    if not archive.exists():
        for part in manifest['parts']:
            path = args.downloads / part['file']
            if not matches(path, part):
                raise SystemExit(f'Missing or damaged part: {path}')
        assembling = archive.with_name(archive.name + '.assembling')
        try:
            with assembling.open('wb') as destination:
                for part in manifest['parts']:
                    with (args.downloads / part['file']).open('rb') as stream:
                        shutil.copyfileobj(stream, destination, 4 * 1024 * 1024)
            if not matches(assembling, manifest['archive']):
                raise SystemExit('Reassembled archive hash mismatch; original project assets were not changed.')
            os.replace(assembling, archive)
        finally:
            assembling.unlink(missing_ok=True)
    expected = {entry['file']: entry for entry in manifest['files'] if entry['storage'] == 'release'}
    seen = set()
    with tarfile.open(archive, 'r|gz') as bundle:
        for member in bundle:
            name = PurePosixPath(member.name)
            if member.name not in expected or name.is_absolute() or '..' in name.parts or not member.isfile():
                raise SystemExit(f'Unexpected archive entry: {member.name}')
            destination = project.joinpath(*name.parts)
            if not destination.resolve().is_relative_to(project):
                raise SystemExit(f'Asset path escapes project: {member.name}')
            destination.parent.mkdir(parents=True, exist_ok=True)
            if not matches(destination, expected[member.name]):
                temporary = destination.with_name(destination.name + '.restoring')
                try:
                    with bundle.extractfile(member) as stream, temporary.open('wb') as target:
                        shutil.copyfileobj(stream, target, 4 * 1024 * 1024)
                    if not matches(temporary, expected[member.name]):
                        raise SystemExit(f'Asset verification failed: {member.name}')
                    os.chmod(temporary, member.mode & 0o777)
                    os.replace(temporary, destination)
                finally:
                    temporary.unlink(missing_ok=True)
            seen.add(member.name)
    if seen != set(expected):
        raise SystemExit('Archive is missing assets listed in the manifest.')
    print(f'Restored and verified {len(seen)} assets in {project}')
    print('Open this folder in Unity Hub with Unity 6000.3.21f1.')


if __name__ == '__main__':
    main()
