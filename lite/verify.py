"""Check the exact output set and the local SHA256 file before packaging."""
import hashlib
from pathlib import Path
import sys

PROGRAMS = {"WinRust-Lite.exe", "photoview.exe", "rust-explorer.exe"}
DOCS = {"LICENSE-MIT", "LICENSE-APACHE", "README.md", "SHA256SUMS.txt"}

def verify(folder):
    entries = list(folder.iterdir())
    if {p.name for p in entries} != PROGRAMS | DOCS or any(
        p.is_symlink() or not p.is_file() for p in entries
    ):
        raise ValueError("Missing or unexpected output")
    expected = []
    for name in sorted(PROGRAMS):
        data = (folder/name).read_bytes()
        if data[:2] != b"MZ":
            raise ValueError("Missing executable header in " + name)
        expected.append(hashlib.sha256(data).hexdigest().upper() + "  " + name)
    if sorted((folder/"SHA256SUMS.txt").read_text("ascii").splitlines()) != sorted(expected):
        raise ValueError("Hash mismatch")
    print(*expected, sep="\n")

if __name__ == "__main__":
    verify(Path(sys.argv[1]))
