# Starts the hand tracking sidecar. Examples: .\run_gesture.ps1 --preview   |   .\run_gesture.ps1 --fake
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
& "$here\.venv\Scripts\python.exe" "$here\hand_server.py" @args
