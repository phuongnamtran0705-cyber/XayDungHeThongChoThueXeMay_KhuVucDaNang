-- Run after seed_danang_demo.sql. Stop Server/Clients first.
SET NAMES utf8mb4;
USE rentmtb;
-- Keep FK supported when removing the original UNIQUE(user_id).
SET @sql = IF(EXISTS(SELECT 1 FROM information_schema.statistics WHERE table_schema=DATABASE() AND table_name='shops' AND index_name='ix_shops_owner'), 'SELECT 1', 'ALTER TABLE shops ADD INDEX ix_shops_owner (user_id)');
PREPARE migration_stmt FROM @sql; EXECUTE migration_stmt; DEALLOCATE PREPARE migration_stmt;
SET @unique_owner = (SELECT index_name FROM information_schema.statistics WHERE table_schema=DATABASE() AND table_name='shops' AND column_name='user_id' AND non_unique=0 AND index_name<>'PRIMARY' LIMIT 1);
SET @sql = IF(@unique_owner IS NULL,'SELECT 1',CONCAT('ALTER TABLE shops DROP INDEX `',REPLACE(@unique_owner,'`','``'),'`'));
PREPARE migration_stmt FROM @sql; EXECUTE migration_stmt; DEALLOCATE PREPARE migration_stmt;
START TRANSACTION;
UPDATE shops sh JOIN users old_owner ON old_owner.id=sh.user_id JOIN users main_owner ON main_owner.email='shop_owner@rentmtb.test' AND main_owner.role='shop_owner' AND main_owner.status='active'
SET sh.user_id=main_owner.id
WHERE old_owner.email IN ('shop_owner.thanhkhe@rentmtb.test','shop_owner.sontra@rentmtb.test','shop_owner.nguhanhson@rentmtb.test','shop_owner.lienchieu@rentmtb.test','shop_owner.camle@rentmtb.test','shop_owner.hoavang@rentmtb.test');
UPDATE users u SET u.status='locked' WHERE u.role='shop_owner' AND u.email IN ('shop_owner.thanhkhe@rentmtb.test','shop_owner.sontra@rentmtb.test','shop_owner.nguhanhson@rentmtb.test','shop_owner.lienchieu@rentmtb.test','shop_owner.camle@rentmtb.test','shop_owner.hoavang@rentmtb.test') AND NOT EXISTS(SELECT 1 FROM shops sh WHERE sh.user_id=u.id);
COMMIT;
SELECT sh.id,sh.name,sh.district,u.email AS owner_email,COUNT(v.id) AS vehicle_count FROM shops sh JOIN users u ON u.id=sh.user_id LEFT JOIN vehicles v ON v.shop_id=sh.id GROUP BY sh.id,sh.name,sh.district,u.email;
SELECT COUNT(*) AS total_vehicles FROM vehicles;
SELECT COUNT(*) AS active_owners FROM users WHERE role='shop_owner' AND status='active';
