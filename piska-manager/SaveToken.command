#!/bin/zsh
set -eu
cd "${0:A:h}"
umask 077
echo 'Сохранение в связке ключей macOS. Вставь токен бота при запросе password. Если появится verify, повтори ввод.'
/usr/bin/security add-generic-password -U -a 1168633708941688914 -s 'PiSka Manager Discord' -w
echo 'Запись сохранена. Проверяю подключение без изменений на сервере.'
exec ./Preview.command
