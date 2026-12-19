#!/bin/bash
# Резервная копия базы данных TojTech. Запуск: ./deploy/backup.sh
# Для ежедневного запуска добавьте в crontab: 0 3 * * * cd /opt/tojtech && ./deploy/backup.sh
set -e
mkdir -p backups
FILE="backups/tojtech_$(date +%Y-%m-%d_%H-%M).sql.gz"
docker compose exec -T db pg_dump -U tojtech tojtech | gzip > "$FILE"
echo "Копия сохранена: $FILE"
# Храним копии за последние 14 дней
find backups -name "tojtech_*.sql.gz" -mtime +14 -delete
