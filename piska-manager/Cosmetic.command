#!/bin/zsh
set -eu
set -o pipefail
cd "${0:A:h}"
umask 077
/usr/local/bin/python3 -I -B roles.py --cosmetic 2>&1 | tee cosmetic-result.txt
