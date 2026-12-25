#!/bin/sh
set -eu

: "${JWT_KEY:?Set JWT_KEY to a unique secret of at least 32 characters}"
: "${ConnectionStrings__DefaultConnection:?Set ConnectionStrings__DefaultConnection to the PostgreSQL connection string}"

if [ "${#JWT_KEY}" -lt 32 ]; then
    echo "JWT_KEY must contain at least 32 characters" >&2
    exit 1
fi

export Jwt__Key="$JWT_KEY"
export Jwt__Issuer="${JWT_ISSUER:-Gorynych}"
export Jwt__Audience="${JWT_AUDIENCE:-Gorynych}"
export Jwt__ExpiresMinutes="${JWT_EXPIRES_MINUTES:-60}"

mkdir -p /app/backend/uploads
chown app:app /app/backend/uploads
chmod u+rwx /app/backend/uploads

export HOME=/home/app
exec gosu app dotnet Gorinich.dll --urls "http://0.0.0.0:${PORT:-8080}"
