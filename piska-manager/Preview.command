#!/bin/zsh
cd "${0:A:h}" || exit 1
echo 'PiSka SquAd — только просмотр ролей. Токен из связки ключей macOS.'
umask 077
/usr/local/bin/python3 -I -B roles.py 2>preview-error.txt | tee preview-result.txt
cat preview-error.txt
read -r 'reply?Нажми Enter, чтобы закрыть окно.'
