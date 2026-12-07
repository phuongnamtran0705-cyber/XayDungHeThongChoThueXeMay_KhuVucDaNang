-- Local test database only. Never run against production.
USE rentmtb;
START TRANSACTION;
INSERT INTO users(name,email,password,role) VALUES ('Demo admin','admin@rentmtb.test','pbkdf2$600000$W17sIEysExr0IVq1E/45Ow==$Jz+e/eWLHE1jo/lCv2zZ2egMQDauV5lYAs6WGfDbmtc=','admin') ON DUPLICATE KEY UPDATE id=id;
INSERT INTO users(name,email,password,role) VALUES ('Demo customer','customer@rentmtb.test','pbkdf2$600000$PhI4hSY9daboh7OP4zlWaw==$GlF3j4N98tQKe744w3NNOM2rNxv4cE1Vs5dddtcUOpM=','customer') ON DUPLICATE KEY UPDATE id=id;
INSERT INTO users(name,email,password,role) VALUES ('Demo shop_owner','shop_owner@rentmtb.test','pbkdf2$600000$o6NOSeVZs2u0XiFEilkhxQ==$E1vD5Q7MitvQOeFIzeo+MpKDc5oADfjSW0GrM+lTJ24=','shop_owner') ON DUPLICATE KEY UPDATE id=id;
INSERT INTO users(name,email,password,role) VALUES ('Demo receptionist','receptionist@rentmtb.test','pbkdf2$600000$wTUg4ZgthdMKhcvq9bQj7w==$DhnTUpI4hnXoAhmTQzThTs9nvVKRO4/vRjdIDZBxbXo=','receptionist') ON DUPLICATE KEY UPDATE id=id;
INSERT INTO users(name,email,password,role) VALUES ('Demo technician','technician@rentmtb.test','pbkdf2$600000$opgfhQFlrbVhkmeITqbv+w==$ZN0NLP5cpwxOwTT8vs80T539Zc37k5G2CjV+qRnlZx0=','technician') ON DUPLICATE KEY UPDATE id=id;
INSERT INTO shops
(user_id, name, phone, address, district, status)
SELECT u.id, 'RentMTB Demo', '0900000000',
       'Dia chi demo', 'Hai Chau', 'approved'
FROM users u
WHERE u.email = 'shop_owner@rentmtb.test'
AND u.role = 'shop_owner'
AND NOT EXISTS (
    SELECT 1 FROM shops s
    WHERE s.user_id = u.id
);

INSERT INTO staff_profiles
(user_id, shop_id, position)
SELECT u.id, s.id, u.role
FROM users u
JOIN users o
    ON o.email = 'shop_owner@rentmtb.test'
JOIN shops s
    ON s.user_id = o.id
WHERE u.email IN (
    'receptionist@rentmtb.test',
    'technician@rentmtb.test'
)
AND u.role IN ('receptionist', 'technician')
AND NOT EXISTS (
    SELECT 1 FROM staff_profiles sp
    WHERE sp.user_id = u.id
);