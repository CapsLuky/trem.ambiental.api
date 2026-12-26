#!/bin/sh
set -eu
cd "$(dirname "$0")"
umask 077
set -C
if [ -e .env ]; then
  echo 'Keeping existing .env'
  exit 0
fi
command -v openssl >/dev/null
while IFS='=' read -r key value; do
  printf '%s=%s\n' "$key" "$(openssl rand -hex 24)"
done < .env.example > .env
