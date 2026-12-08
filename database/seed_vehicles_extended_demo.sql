-- Additional fictional demo inventory; no actual vehicles or live prices.
-- Requires existing approved demo shop and four seeded categories.
-- Does not delete or update any existing rows; safe to rerun sequentially.
USE rentmtb;
START TRANSACTION;
INSERT INTO vehicles(shop_id,vehicle_category_id,name,brand,model,license_plate,price_per_day,deposit_amount,delivery_fee,description)
SELECT s.id,c.id,d.name,d.brand,d.model,d.plate,d.price,d.deposit,20000,'Du lieu xe mau - khong phai xe thuc te'
FROM shops s JOIN users u ON u.id=s.user_id
CROSS JOIN (
SELECT 'Honda Wave RSX' AS name,'Honda' AS brand,'Wave RSX' AS model,'DEMO-006' AS plate,'xe-so' AS slug,95000 AS price,500000 AS deposit
UNION ALL
SELECT 'Honda Future','Honda','Future','DEMO-007','xe-so',110000,600000
UNION ALL
SELECT 'Yamaha Sirius','Yamaha','Sirius','DEMO-008','xe-so',90000,500000
UNION ALL
SELECT 'Yamaha Jupiter','Yamaha','Jupiter','DEMO-009','xe-so',100000,500000
UNION ALL
SELECT 'Honda Blade','Honda','Blade','DEMO-010','xe-so',90000,500000
UNION ALL
SELECT 'Honda Vision','Honda','Vision','DEMO-011','xe-ga',130000,700000
UNION ALL
SELECT 'Honda Air Blade','Honda','Air Blade','DEMO-012','xe-ga',160000,900000
UNION ALL
SELECT 'Honda Lead','Honda','Lead','DEMO-013','xe-ga',150000,800000
UNION ALL
SELECT 'Honda SH Mode','Honda','SH Mode','DEMO-014','xe-ga',180000,1000000
UNION ALL
SELECT 'Honda Vario','Honda','Vario','DEMO-015','xe-ga',170000,900000
UNION ALL
SELECT 'Yamaha Janus','Yamaha','Janus','DEMO-016','xe-ga',120000,600000
UNION ALL
SELECT 'Yamaha Grande','Yamaha','Grande','DEMO-017','xe-ga',150000,800000
UNION ALL
SELECT 'Yamaha FreeGo','Yamaha','FreeGo','DEMO-018','xe-ga',140000,700000
UNION ALL
SELECT 'Yamaha Latte','Yamaha','Latte','DEMO-019','xe-ga',130000,700000
UNION ALL
SELECT 'Suzuki Address','Suzuki','Address','DEMO-020','xe-ga',120000,600000
UNION ALL
SELECT 'VinFast Evo200','VinFast','Evo200','DEMO-021','xe-dien',110000,600000
UNION ALL
SELECT 'VinFast Feliz S','VinFast','Feliz S','DEMO-022','xe-dien',130000,700000
UNION ALL
SELECT 'VinFast Klara S','VinFast','Klara S','DEMO-023','xe-dien',150000,800000
UNION ALL
SELECT 'Yadea G5','Yadea','G5','DEMO-024','xe-dien',110000,600000
UNION ALL
SELECT 'Dat Bike Weaver','Dat Bike','Weaver','DEMO-025','xe-dien',180000,1000000
UNION ALL
SELECT 'SYM Elegant 50','SYM','Elegant 50','DEMO-026','xe-50cc',85000,400000
UNION ALL
SELECT 'SYM Angela 50','SYM','Angela 50','DEMO-027','xe-50cc',85000,400000
UNION ALL
SELECT 'Kymco Like 50','Kymco','Like 50','DEMO-028','xe-50cc',95000,450000
UNION ALL
SELECT 'Cub 50 demo','Demo','Cub 50','DEMO-029','xe-50cc',80000,400000
UNION ALL
SELECT 'Wave 50 demo','Demo','Wave 50','DEMO-030','xe-50cc',80000,400000
) d JOIN vehicle_categories c ON c.slug=d.slug
WHERE u.email='shop_owner@rentmtb.test' AND s.status='approved'
AND NOT EXISTS (SELECT 1 FROM vehicles v WHERE v.license_plate=d.plate);
COMMIT;
SELECT c.name AS category, COUNT(*) AS demo_count FROM vehicles v JOIN vehicle_categories c ON c.id=v.vehicle_category_id WHERE v.license_plate LIKE 'DEMO-%' GROUP BY c.id,c.name;
SELECT COUNT(*) AS total_demo_vehicles FROM vehicles WHERE license_plate LIKE 'DEMO-%';
