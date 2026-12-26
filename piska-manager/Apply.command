#!/bin/zsh
set -eu
set -o pipefail
cd "${0:A:h}"
umask 077
/usr/local/bin/python3 -I -B roles.py --apply 2>&1 | tee apply-result.txt
/usr/local/bin/python3 -I -B roles.py 2>&1 | tee after-result.txt
