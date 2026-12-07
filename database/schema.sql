CREATE DATABASE IF NOT EXISTS rentmtb CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;

USE rentmtb;


CREATE TABLE IF NOT EXISTS users (
  id BIGINT UNSIGNED AUTO_INCREMENT PRIMARY KEY,
  `name` VARCHAR(255) NOT NULL,
  `email` VARCHAR(255) NOT NULL,
  `password` VARCHAR(255) NOT NULL,
  `phone` VARCHAR(20) NULL,
  `avatar` VARCHAR(255) NULL,
  `role` ENUM('customer','receptionist','technician','shop_owner','admin') NOT NULL DEFAULT 'customer',
  `identity_number` VARCHAR(50) NULL,
  `driver_license` VARCHAR(50) NULL,
  `address` TEXT NULL,
  `status` ENUM('active','locked') NOT NULL DEFAULT 'active',
  `created_at` TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
  `updated_at` TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
  UNIQUE (email)
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS shops (
  id BIGINT UNSIGNED AUTO_INCREMENT PRIMARY KEY,
  `user_id` BIGINT UNSIGNED NOT NULL,
  `name` VARCHAR(255) NOT NULL,
  `phone` VARCHAR(20) NOT NULL,
  `email` VARCHAR(255) NULL,
  `address` TEXT NOT NULL,
  `description` TEXT NULL,
  `logo` VARCHAR(255) NULL,
  `status` ENUM('pending','approved','rejected','locked') NOT NULL DEFAULT 'pending',
  `created_at` TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
  `updated_at` TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
  district VARCHAR(100) NULL,
  FOREIGN KEY (`user_id`) REFERENCES users(id),
  UNIQUE (user_id)
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS vehicle_categories (
  id BIGINT UNSIGNED AUTO_INCREMENT PRIMARY KEY,
  `name` VARCHAR(255) NOT NULL,
  `slug` VARCHAR(255) NOT NULL,
  `description` TEXT NULL,
  `created_at` TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
  `updated_at` TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
  UNIQUE (slug)
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS vehicles (
  id BIGINT UNSIGNED AUTO_INCREMENT PRIMARY KEY,
  `shop_id` BIGINT UNSIGNED NOT NULL,
  `vehicle_category_id` BIGINT UNSIGNED NOT NULL,
  `name` VARCHAR(255) NOT NULL,
  `brand` VARCHAR(100) NULL,
  `model` VARCHAR(100) NULL,
  `license_plate` VARCHAR(20) NOT NULL,
  `engine_capacity` VARCHAR(50) NULL,
  `manufacture_year` YEAR NULL,
  `color` VARCHAR(50) NULL,
  `price_per_day` DECIMAL(10,2) NOT NULL DEFAULT 0,
  `deposit_amount` DECIMAL(10,2) NOT NULL DEFAULT 0,
  `delivery_fee` DECIMAL(10,2) NOT NULL DEFAULT 0,
  `license_required` BOOLEAN NOT NULL DEFAULT 1,
  `description` TEXT NULL,
  `status` ENUM('available','maintenance','hidden') NOT NULL DEFAULT 'available',
  `created_at` TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
  `updated_at` TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
  FOREIGN KEY (`shop_id`) REFERENCES shops(id),
  FOREIGN KEY (`vehicle_category_id`) REFERENCES vehicle_categories(id),
  UNIQUE (license_plate),
  CHECK (price_per_day >= 0),
  CHECK (deposit_amount >= 0),
  CHECK (delivery_fee >= 0)
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS vehicle_images (
  id BIGINT UNSIGNED AUTO_INCREMENT PRIMARY KEY,
  `vehicle_id` BIGINT UNSIGNED NOT NULL,
  `image_path` VARCHAR(255) NOT NULL,
  `is_primary` BOOLEAN NOT NULL DEFAULT 0,
  `created_at` TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
  `updated_at` TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
  FOREIGN KEY (`vehicle_id`) REFERENCES vehicles(id)
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS bookings (
  id BIGINT UNSIGNED AUTO_INCREMENT PRIMARY KEY,
  `booking_code` VARCHAR(50) NOT NULL,
  `user_id` BIGINT UNSIGNED NOT NULL,
  `vehicle_id` BIGINT UNSIGNED NOT NULL,
  `start_at` DATETIME NOT NULL,
  `end_at` DATETIME NOT NULL,
  `rental_days` INT NOT NULL,
  `price_per_day` DECIMAL(10,2) NOT NULL,
  `rental_price` DECIMAL(10,2) NOT NULL,
  `delivery_fee` DECIMAL(10,2) NOT NULL DEFAULT 0,
  `deposit_amount` DECIMAL(10,2) NOT NULL DEFAULT 0,
  `total_amount` DECIMAL(10,2) NOT NULL,
  `receive_method` ENUM('pickup','delivery') NOT NULL DEFAULT 'pickup',
  `delivery_address` TEXT NULL,
  `payment_method` ENUM('cash','bank_transfer','vietqr') NULL,
  `status` ENUM('pending','confirmed','delivering','renting','waiting_return','completed','rejected','cancelled','disputed') NOT NULL DEFAULT 'pending',
  `note` TEXT NULL,
  `created_at` TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
  `updated_at` TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
  confirmed_by BIGINT UNSIGNED NULL,
  assigned_receptionist_id BIGINT UNSIGNED NULL,
  pickup_technician_id BIGINT UNSIGNED NULL,
  return_technician_id BIGINT UNSIGNED NULL,
  FOREIGN KEY (`user_id`) REFERENCES users(id),
  FOREIGN KEY (`vehicle_id`) REFERENCES vehicles(id),
  FOREIGN KEY (confirmed_by) REFERENCES users(id),
  FOREIGN KEY (assigned_receptionist_id) REFERENCES users(id),
  FOREIGN KEY (pickup_technician_id) REFERENCES users(id),
  FOREIGN KEY (return_technician_id) REFERENCES users(id),
  UNIQUE (booking_code),
  CHECK (end_at > start_at),
  CHECK (rental_days > 0),
  CHECK (rental_price >= 0),
  CHECK (price_per_day >= 0),
  CHECK (deposit_amount >= 0),
  CHECK (delivery_fee >= 0),
  CHECK (total_amount = rental_price + delivery_fee + deposit_amount),
  CHECK (receive_method <> 'delivery' OR delivery_address IS NOT NULL),
  INDEX ix_booking_schedule (vehicle_id,status,start_at,end_at)
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS handover_reports (
  id BIGINT UNSIGNED AUTO_INCREMENT PRIMARY KEY,
  `booking_id` BIGINT UNSIGNED NOT NULL,
  `created_by` BIGINT UNSIGNED NOT NULL,
  `report_type` ENUM('pickup','return') NOT NULL,
  `odometer` INT NULL,
  `fuel_level` VARCHAR(50) NULL,
  `brake_status` VARCHAR(50) NULL,
  `tire_status` VARCHAR(50) NULL,
  `light_status` VARCHAR(50) NULL,
  `mirror_status` VARCHAR(50) NULL,
  `scratch_description` TEXT NULL,
  `customer_confirmed_at` DATETIME NULL,
  `shop_confirmed_at` DATETIME NULL,
  `note` TEXT NULL,
  `created_at` TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
  `updated_at` TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
  technician_id BIGINT UNSIGNED NULL,
  FOREIGN KEY (`booking_id`) REFERENCES bookings(id),
  FOREIGN KEY (`created_by`) REFERENCES users(id),
  FOREIGN KEY (technician_id) REFERENCES users(id),
  UNIQUE (booking_id,report_type),
  CHECK (odometer >= 0)
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS handover_images (
  id BIGINT UNSIGNED AUTO_INCREMENT PRIMARY KEY,
  `handover_report_id` BIGINT UNSIGNED NOT NULL,
  `image_path` VARCHAR(255) NOT NULL,
  `image_type` ENUM('front','back','left','right','odometer','fuel','damage','other') NOT NULL DEFAULT 'other',
  `created_at` TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
  `updated_at` TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
  FOREIGN KEY (`handover_report_id`) REFERENCES handover_reports(id)
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS payments (
  id BIGINT UNSIGNED AUTO_INCREMENT PRIMARY KEY,
  `booking_id` BIGINT UNSIGNED NOT NULL,
  `transaction_code` VARCHAR(100) NULL,
  `payment_type` ENUM('rental','deposit','refund','rescue','adjustment') NOT NULL,
  `payment_method` ENUM('cash','bank_transfer','vietqr') NOT NULL,
  `amount` DECIMAL(10,2) NOT NULL,
  `status` ENUM('pending','paid','refunded','failed') NOT NULL DEFAULT 'pending',
  `paid_at` DATETIME NULL,
  `note` TEXT NULL,
  `created_at` TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
  `updated_at` TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
  FOREIGN KEY (`booking_id`) REFERENCES bookings(id),
  UNIQUE (transaction_code),
  CHECK (amount >= 0)
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS rescue_requests (
  id BIGINT UNSIGNED AUTO_INCREMENT PRIMARY KEY,
  `booking_id` BIGINT UNSIGNED NOT NULL,
  `customer_id` BIGINT UNSIGNED NOT NULL,
  `problem_type` VARCHAR(100) NOT NULL,
  `description` TEXT NULL,
  `image_path` VARCHAR(255) NULL,
  `latitude` DECIMAL(10,6) NULL,
  `longitude` DECIMAL(10,6) NULL,
  `address` TEXT NULL,
  `estimated_fee` DECIMAL(10,2) NULL,
  `final_fee` DECIMAL(10,2) NULL,
  `status` ENUM('pending','accepted','processing','resolved','completed','rejected','disputed','cancelled') NOT NULL DEFAULT 'pending',
  `accepted_at` DATETIME NULL,
  `arrived_at` DATETIME NULL,
  `completed_at` DATETIME NULL,
  `created_at` TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
  `updated_at` TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
  assigned_receptionist_id BIGINT UNSIGNED NULL,
  FOREIGN KEY (`booking_id`) REFERENCES bookings(id),
  FOREIGN KEY (`customer_id`) REFERENCES users(id),
  FOREIGN KEY (assigned_receptionist_id) REFERENCES users(id)
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS reviews (
  id BIGINT UNSIGNED AUTO_INCREMENT PRIMARY KEY,
  `booking_id` BIGINT UNSIGNED NOT NULL,
  `user_id` BIGINT UNSIGNED NOT NULL,
  `shop_id` BIGINT UNSIGNED NOT NULL,
  `vehicle_id` BIGINT UNSIGNED NOT NULL,
  `rating` TINYINT NOT NULL,
  `comment` TEXT NULL,
  `status` ENUM('visible','hidden') NOT NULL DEFAULT 'visible',
  `created_at` TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
  `updated_at` TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
  FOREIGN KEY (`booking_id`) REFERENCES bookings(id),
  FOREIGN KEY (`user_id`) REFERENCES users(id),
  FOREIGN KEY (`shop_id`) REFERENCES shops(id),
  FOREIGN KEY (`vehicle_id`) REFERENCES vehicles(id),
  UNIQUE (booking_id),
  CHECK (rating BETWEEN 1 AND 5)
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS staff_profiles (
  id BIGINT UNSIGNED AUTO_INCREMENT PRIMARY KEY,
  `user_id` BIGINT UNSIGNED NOT NULL,
  `shop_id` BIGINT UNSIGNED NOT NULL,
  `staff_code` VARCHAR(30) NULL,
  `position` ENUM('receptionist','technician') NOT NULL,
  `employment_status` ENUM('active','inactive') NOT NULL DEFAULT 'active',
  `hired_at` DATE NULL,
  `created_at` TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
  `updated_at` TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
  FOREIGN KEY (`user_id`) REFERENCES users(id),
  FOREIGN KEY (`shop_id`) REFERENCES shops(id),
  UNIQUE (user_id),
  UNIQUE (staff_code)
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS rental_contracts (
  id BIGINT UNSIGNED AUTO_INCREMENT PRIMARY KEY,
  `booking_id` BIGINT UNSIGNED NOT NULL,
  `contract_code` VARCHAR(50) NOT NULL,
  `version` INT NOT NULL DEFAULT 1,
  `created_by` BIGINT UNSIGNED NOT NULL,
  `lessor_snapshot` JSON NOT NULL,
  `lessee_snapshot` JSON NOT NULL,
  `vehicle_snapshot` JSON NOT NULL,
  `terms_snapshot` LONGTEXT NOT NULL,
  `rent_start` DATETIME NOT NULL,
  `rent_end` DATETIME NOT NULL,
  `rental_amount` DECIMAL(12,2) NOT NULL,
  `deposit_amount` DECIMAL(12,2) NOT NULL DEFAULT 0,
  `status` ENUM('draft','awaiting_signatures','effective','completed','cancelled') NOT NULL DEFAULT 'draft',
  `document_hash` VARCHAR(128) NULL,
  `effective_at` DATETIME NULL,
  `created_at` TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
  `updated_at` TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
  FOREIGN KEY (`booking_id`) REFERENCES bookings(id),
  FOREIGN KEY (`created_by`) REFERENCES users(id),
  UNIQUE (contract_code),
  UNIQUE (booking_id,version),
  CHECK (rent_end > rent_start),
  CHECK (rental_amount >= 0),
  CHECK (deposit_amount >= 0),
  CHECK (version > 0)
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS contract_signatures (
  id BIGINT UNSIGNED AUTO_INCREMENT PRIMARY KEY,
  `contract_id` BIGINT UNSIGNED NOT NULL,
  `signer_user_id` BIGINT UNSIGNED NOT NULL,
  `signer_role` ENUM('customer','representative') NOT NULL,
  `signature_method` ENUM('otp','e_signature','in_person') NOT NULL,
  `signature_evidence_path` VARCHAR(255) NULL,
  `signed_at` DATETIME NOT NULL,
  `ip_address` VARCHAR(45) NULL,
  `document_hash` VARCHAR(128) NOT NULL,
  `created_at` TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
  FOREIGN KEY (`contract_id`) REFERENCES rental_contracts(id),
  FOREIGN KEY (`signer_user_id`) REFERENCES users(id),
  UNIQUE (contract_id,signer_role)
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS rescue_assignments (
  id BIGINT UNSIGNED AUTO_INCREMENT PRIMARY KEY,
  `rescue_request_id` BIGINT UNSIGNED NOT NULL,
  `technician_id` BIGINT UNSIGNED NOT NULL,
  `assigned_by` BIGINT UNSIGNED NOT NULL,
  `status` ENUM('assigned','accepted','en_route','arrived','done','declined') NOT NULL DEFAULT 'assigned',
  `eta_at` DATETIME NULL,
  `accepted_at` DATETIME NULL,
  `arrived_at` DATETIME NULL,
  `completed_at` DATETIME NULL,
  `note` TEXT NULL,
  `created_at` TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
  FOREIGN KEY (`rescue_request_id`) REFERENCES rescue_requests(id),
  FOREIGN KEY (`technician_id`) REFERENCES users(id),
  FOREIGN KEY (`assigned_by`) REFERENCES users(id)
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS incident_logs (
  id BIGINT UNSIGNED AUTO_INCREMENT PRIMARY KEY,
  `rescue_request_id` BIGINT UNSIGNED NOT NULL,
  `actor_user_id` BIGINT UNSIGNED NOT NULL,
  `event_type` VARCHAR(50) NOT NULL,
  `description` TEXT NOT NULL,
  `image_path` VARCHAR(255) NULL,
  `proposed_fee` DECIMAL(12,2) NOT NULL DEFAULT 0,
  `occurred_at` DATETIME NOT NULL,
  `created_at` TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
  FOREIGN KEY (`rescue_request_id`) REFERENCES rescue_requests(id),
  FOREIGN KEY (`actor_user_id`) REFERENCES users(id)
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS deposit_ledger (
  id BIGINT UNSIGNED AUTO_INCREMENT PRIMARY KEY,
  `booking_id` BIGINT UNSIGNED NOT NULL,
  `payment_id` BIGINT UNSIGNED NULL,
  `approved_by` BIGINT UNSIGNED NULL,
  `entry_type` ENUM('hold','adjustment','refund','forfeit') NOT NULL,
  `amount` DECIMAL(12,2) NOT NULL,
  `reason` TEXT NULL,
  `created_at` TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
  FOREIGN KEY (`booking_id`) REFERENCES bookings(id),
  FOREIGN KEY (`payment_id`) REFERENCES payments(id),
  FOREIGN KEY (`approved_by`) REFERENCES users(id),
  CHECK (amount > 0)
) ENGINE=InnoDB;
