# -*- mode: python ; coding: utf-8 -*-
# PyInstaller spec for the LuxAI Record voice backend.

import os
from PyInstaller.utils.hooks import collect_all

_python_src = os.path.abspath(os.path.join(SPECPATH, '..', 'src', 'LuxAIRecordVoiceService'))

block_cipher = None

datas = []
binaries = []
hiddenimports = []

for pkg in ['faster_whisper', 'ctranslate2', 'tokenizers', 'huggingface_hub', 'av']:
    try:
        d, b, h = collect_all(pkg)
        datas += d
        binaries += b
        hiddenimports += h
    except Exception as exc:
        print(f'[spec] Warning: could not collect {pkg}: {exc}')

a = Analysis(
    [os.path.join(_python_src, 'server.py')],
    pathex=[_python_src],
    binaries=binaries,
    datas=datas,
    hiddenimports=hiddenimports + [
        'flask', 'flask_cors', 'werkzeug', 'werkzeug.serving', 'werkzeug.debug',
        'click', 'itsdangerous', 'jinja2', 'markupsafe',
        'settings',
        'services.whisper_transcription',
        'services.command_matching',
        'utils.text_normalization',
        'numpy', 'scipy', 'scipy.signal',
    ],
    hookspath=[],
    runtime_hooks=[],
    excludes=['tkinter', 'matplotlib', 'PIL', 'pandas', 'IPython'],
    win_no_prefer_redirects=False,
    win_private_assemblies=False,
    cipher=block_cipher,
    noarchive=False,
)

pyz = PYZ(a.pure, a.zipped_data, cipher=block_cipher)

exe = EXE(
    pyz,
    a.scripts,
    [],
    exclude_binaries=True,
    name='LuxAIRecordVoiceService',
    debug=False,
    bootloader_ignore_signals=False,
    strip=False,
    upx=False,
    console=True,
    icon=None,
)

coll = COLLECT(
    exe,
    a.binaries,
    a.zipfiles,
    a.datas,
    strip=False,
    upx=False,
    name='LuxAIRecordVoiceService',
)

