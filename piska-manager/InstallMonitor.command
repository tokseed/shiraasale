#!/bin/zsh
set -eu
umask 077
cd "${0:A:h}"
dir="$HOME/Library/Application Support/PiskaManager"
label=local.piska.activity
plist="$HOME/Library/LaunchAgents/$label.plist"
mkdir -p "$dir" "$HOME/Library/LaunchAgents"
export SSL_CERT_FILE=/etc/ssl/cert.pem
/usr/local/bin/python3 -m venv "$dir/venv"
"$dir/venv/bin/python" -m pip install 'discord.py>=2.5,<3'
"$dir/venv/bin/python" -c 'import discord; print(discord.__version__)'
launchctl bootout "gui/$UID/$label" 2>/dev/null || true
cp monitor.py inactivity.py "$dir/"
/usr/local/bin/python3 - "$dir" "$label" "$plist" <<'PY'
import plistlib,sys
d,label,file=sys.argv[1:]
with open(file,'wb') as f:
    plistlib.dump(dict(Label=label,WorkingDirectory=d,ProgramArguments=[d+'/venv/bin/python','-u',d+'/monitor.py'],
        RunAtLoad=True,KeepAlive=True,ThrottleInterval=120,EnvironmentVariables={'SSL_CERT_FILE':'/etc/ssl/cert.pem'},
        StandardOutPath=d+'/monitor.log',StandardErrorPath=d+'/monitor.log'),f)
PY
plutil -lint "$plist"
launchctl bootstrap "gui/$UID" "$plist"
sleep 8
tail -12 "$dir/monitor.log"
