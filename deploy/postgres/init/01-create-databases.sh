#!/bin/bash
# Создаёт по одной БД и одному пользователю на микросервис (database per service).
# Имена БД соответствуют описанию БД (лаб. №2). У Report Service собственной БД нет.
# Пароли берутся из переменных окружения контейнера (см. deploy/.env), в репозитории их нет.
set -euo pipefail

create_db() {
  local db="$1" user="$2" pass="$3"

  psql -v ON_ERROR_STOP=1 --username "$POSTGRES_USER" --dbname postgres \
       -v dbname="$db" -v dbuser="$user" -v dbpass="$pass" <<'EOSQL'
CREATE USER :"dbuser" WITH PASSWORD :'dbpass';
CREATE DATABASE :"dbname" OWNER :"dbuser";
REVOKE CONNECT ON DATABASE :"dbname" FROM PUBLIC;
EOSQL
}

create_db identity_db    "$IDENTITY_DB_USER"    "$IDENTITY_DB_PASSWORD"
create_db patient_db     "$PATIENT_DB_USER"     "$PATIENT_DB_PASSWORD"
create_db doctor_db      "$DOCTOR_DB_USER"      "$DOCTOR_DB_PASSWORD"
create_db appointment_db "$APPOINTMENT_DB_USER" "$APPOINTMENT_DB_PASSWORD"
