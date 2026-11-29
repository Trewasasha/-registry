-- 1. Создаем пользователей
CREATE USER identity_user WITH PASSWORD '2746';
CREATE USER patients_user WITH PASSWORD '2746';
CREATE USER doctors_user WITH PASSWORD '2746';
CREATE USER appointments_user WITH PASSWORD '2746';
CREATE USER reports_user WITH PASSWORD '2746';

-- 2. Создаем базы данных и сразу назначаем владельцев
CREATE DATABASE identity_db OWNER identity_user;
CREATE DATABASE patients_db OWNER patients_user;
CREATE DATABASE doctors_db OWNER doctors_user;
CREATE DATABASE appointments_db OWNER appointments_user;
CREATE DATABASE reports_db OWNER reports_user;

-- 3. Явно выдаем права на схему public для каждой БД (Критично для PostgreSQL 15+)
\connect identity_db
GRANT ALL ON SCHEMA public TO identity_user;
GRANT ALL ON ALL TABLES IN SCHEMA public TO identity_user;
GRANT ALL ON ALL SEQUENCES IN SCHEMA public TO identity_user;

\connect patients_db
GRANT ALL ON SCHEMA public TO patients_user;
GRANT ALL ON ALL TABLES IN SCHEMA public TO patients_user;
GRANT ALL ON ALL SEQUENCES IN SCHEMA public TO patients_user;

\connect doctors_db
GRANT ALL ON SCHEMA public TO doctors_user;
GRANT ALL ON ALL TABLES IN SCHEMA public TO doctors_user;
GRANT ALL ON ALL SEQUENCES IN SCHEMA public TO doctors_user;

\connect appointments_db
GRANT ALL ON SCHEMA public TO appointments_user;
GRANT ALL ON ALL TABLES IN SCHEMA public TO appointments_user;
GRANT ALL ON ALL SEQUENCES IN SCHEMA public TO appointments_user;

\connect reports_db
GRANT ALL ON SCHEMA public TO reports_user;
GRANT ALL ON ALL TABLES IN SCHEMA public TO reports_user;
GRANT ALL ON ALL SEQUENCES IN SCHEMA public TO reports_user;