# One-time setup for a new machine: creates gesture\.venv and installs MediaPipe.
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
py -3 -m venv "$here\.venv"
& "$here\.venv\Scripts\python.exe" -m pip install --upgrade pip
& "$here\.venv\Scripts\python.exe" -m pip install -r "$here\requirements.txt"
