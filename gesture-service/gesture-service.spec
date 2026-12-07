# PyInstaller spec of the gesture service (stage 7, ADR 0037).
#
#     uv run pyinstaller gesture-service.spec --noconfirm
#
# Builds dist/gesture-service/gesture-service.exe (one folder, console app: the main app starts
# it hidden with --port N --exit-on-stdin-eof, ADR 0020). The installer copies the folder next to
# HandMouse.exe, where ServiceLocator finds it.

from PyInstaller.utils.hooks import collect_data_files, collect_dynamic_libs

datas = collect_data_files("mediapipe") + [
    ("gesture_service/models/hand_landmarker.task", "gesture_service/models"),
]
binaries = collect_dynamic_libs("mediapipe")

a = Analysis(
    ["gesture_service/__main__.py"],
    pathex=["."],
    binaries=binaries,
    datas=datas,
    hiddenimports=["gesture_service.tools.monitor"],
    excludes=["tkinter", "pytest"],  # matplotlib is imported by mediapipe
    noarchive=False,
)
pyz = PYZ(a.pure)
exe = EXE(
    pyz,
    a.scripts,
    [],
    exclude_binaries=True,
    name="gesture-service",
    console=True,
    icon="../app/src/HandMouse.App/Assets/app.ico",
)
coll = COLLECT(exe, a.binaries, a.datas, name="gesture-service")
