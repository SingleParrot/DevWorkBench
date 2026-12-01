-- Run this first while connected to the default 'postgres' database if needed:
-- CREATE DATABASE devworkbench;
-- Then connect your query/session to 'devworkbench' and run the script below:

DROP TABLE IF EXISTS "Jwt" CASCADE;
DROP TABLE IF EXISTS "User" CASCADE;
DROP TABLE IF EXISTS "Role" CASCADE;

CREATE TABLE "Role" (
    roleid bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    rolename VARCHAR(50) UNIQUE NOT NULL
);

CREATE TABLE "User" (
    userid bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    username VARCHAR(50) UNIQUE NOT NULL,
    userpassword VARCHAR(255) NOT NULL,
    email TEXT UNIQUE NOT NULL,
    created_at TIMESTAMPTZ DEFAULT NOW(),
    isactive BOOLEAN NOT NULL DEFAULT FALSE,
    roleid bigint NOT NULL DEFAULT 1,
    CONSTRAINT fk_user_role
        FOREIGN KEY (roleid)
        REFERENCES "Role"(roleid)
        ON DELETE RESTRICT
);

CREATE TABLE "Jwt" (
    jwtid bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    userid bigint NOT NULL,
    token TEXT NOT NULL,
    token_type VARCHAR(50) NOT NULL,
    created_at TIMESTAMPTZ DEFAULT NOW(),
    revoked_at TIMESTAMPTZ,
    CONSTRAINT fk_user_jwt
        FOREIGN KEY (userid)
        REFERENCES "User"(userid)
        ON DELETE CASCADE
);

-- Roles (1 = user, 2 = admin)
INSERT INTO "Role" (rolename) VALUES ('user');
INSERT INTO "Role" (rolename) VALUES ('admin');

-- Default admin user for testing purposes
INSERT INTO "User" (username, userpassword, email, isactive, roleid)
VALUES ('devworkbench', 'devworkbench', 'devworkbench@example.com', TRUE, 2);

-- Standard users (roleid = 1)
INSERT INTO "User" (username, userpassword, email, isactive, roleid)
VALUES ('user_one', 'passwort123', 'user.one@example.com', TRUE, 1);

INSERT INTO "User" (username, userpassword, email, isactive, roleid)
VALUES ('user_two', 'passwort123', 'user.two@example.com', TRUE, 1);

INSERT INTO "User" (username, userpassword, email, isactive, roleid)
VALUES ('user_three', 'passwort123', 'user.three@example.com', TRUE, 1);