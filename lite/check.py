"""Regression checks for Lite packaging and startup, not a malware scanner."""
from pathlib import Path
root = Path(__file__).resolve().parents[1]
def read(path):
    return (root/path).read_text(encoding="utf-8")
for name in ("rust-explorer", "photoview"):
    main = read(f"plugins/{name}/src/main.rs").split("fn main() {",1)[1]
    assert "lite_is_admin() } != 0" in main[:180]
    if name == "rust-explorer":
        assert "let desktop = false;" in main and '"--desktop"' not in main
        assert "import_explorer_once" not in main and "import_command()" not in main
build = read("lite/build.ps1")
assert "--locked" in build and "-p rust-explorer -p photoview --bins" in build
dock = read("lite/Dock.cs")
assert "WindowsBuiltInRole.Administrator" in dock
assert "FileAttributes.ReparsePoint" in dock
for term in ("schtasks", "set-mppreference", "winrust.exe", "plugin-launcher", "runas", "shell_traywnd"):
    assert term not in (build+dock+read(".github/workflows/build.yml")).lower(), term
print("Lite source checks passed")
