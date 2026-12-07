-- Demo only; requires seed_accounts_demo.sql and seed.sql.
USE rentmtb;
START TRANSACTION;
INSERT INTO vehicles(shop_id,vehicle_category_id,name,brand,model,license_plate,price_per_day,deposit_amount,delivery_fee,description)
SELECT s.id,c.id,d.name,d.brand,d.model,d.plate,d.price,d.deposit,20000,'Xe demo' FROM shops s JOIN users u ON u.id=s.user_id
CROSS JOIN (SELECT 'Honda Wave Alpha' name,'Honda' brand,'Wave Alpha' model,'DEMO-001' plate,'xe-so' slug,90000 price,500000 deposit UNION ALL SELECT 'Honda Vision','Honda','Vision','DEMO-002','xe-ga',130000,700000 UNION ALL SELECT 'Yamaha Janus','Yamaha','Janus','DEMO-003','xe-ga',120000,600000 UNION ALL SELECT 'Xe dien demo','Demo','E1','DEMO-004','xe-dien',100000,500000 UNION ALL SELECT 'Xe 50cc demo','Demo','50cc','DEMO-005','xe-50cc',80000,400000) d
JOIN vehicle_categories c ON c.slug=d.slug
WHERE u.email='shop_owner@rentmtb.test' AND s.status='approved' AND NOT EXISTS (SELECT 1 FROM vehicles v WHERE v.license_plate=d.plate);
COMMIT;
SELECT id,name,license_plate,price_per_day,status FROM vehicles WHERE license_plate LIKE 'DEMO-%';
