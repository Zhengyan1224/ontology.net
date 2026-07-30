-- E-Commerce / Order Management test database for ontology verification

-- Categories
CREATE TABLE IF NOT EXISTS categories (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    name TEXT NOT NULL,
    description TEXT,
    parent_id INTEGER REFERENCES categories(id),
    sort_order INTEGER DEFAULT 0,
    is_active INTEGER DEFAULT 1,
    created_at TEXT DEFAULT (datetime('now')),
    updated_at TEXT DEFAULT (datetime('now'))
);

-- Products
CREATE TABLE IF NOT EXISTS products (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    sku TEXT NOT NULL UNIQUE,
    name TEXT NOT NULL,
    description TEXT,
    category_id INTEGER REFERENCES categories(id),
    unit_price REAL NOT NULL,
    cost_price REAL,
    unit_weight REAL,
    unit TEXT DEFAULT 'piece',
    is_active INTEGER DEFAULT 1,
    created_at TEXT DEFAULT (datetime('now')),
    updated_at TEXT DEFAULT (datetime('now'))
);

-- Suppliers
CREATE TABLE IF NOT EXISTS suppliers (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    code TEXT NOT NULL UNIQUE,
    name TEXT NOT NULL,
    contact_person TEXT,
    phone TEXT,
    email TEXT,
    address TEXT,
    payment_terms TEXT DEFAULT 'net30',
    is_active INTEGER DEFAULT 1,
    created_at TEXT DEFAULT (datetime('now'))
);

-- Inventory
CREATE TABLE IF NOT EXISTS inventory (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    product_id INTEGER NOT NULL REFERENCES products(id),
    warehouse_code TEXT NOT NULL DEFAULT 'WH-001',
    quantity INTEGER NOT NULL DEFAULT 0,
    min_stock INTEGER DEFAULT 10,
    max_stock INTEGER DEFAULT 1000,
    updated_at TEXT DEFAULT (datetime('now'))
);

-- Users
CREATE TABLE IF NOT EXISTS users (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    username TEXT NOT NULL UNIQUE,
    email TEXT NOT NULL UNIQUE,
    full_name TEXT NOT NULL,
    phone TEXT,
    role TEXT DEFAULT 'customer' CHECK(role IN ('admin','manager','customer')),
    is_active INTEGER DEFAULT 1,
    created_at TEXT DEFAULT (datetime('now'))
);

-- Orders
CREATE TABLE IF NOT EXISTS orders (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    order_no TEXT NOT NULL UNIQUE,
    user_id INTEGER NOT NULL REFERENCES users(id),
    status TEXT NOT NULL DEFAULT 'pending' CHECK(status IN ('pending','confirmed','shipped','delivered','cancelled')),
    total_amount REAL NOT NULL,
    discount_amount REAL DEFAULT 0,
    shipping_address TEXT,
    notes TEXT,
    created_at TEXT DEFAULT (datetime('now')),
    updated_at TEXT DEFAULT (datetime('now'))
);

-- Order Items
CREATE TABLE IF NOT EXISTS order_items (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    order_id INTEGER NOT NULL REFERENCES orders(id),
    product_id INTEGER NOT NULL REFERENCES products(id),
    quantity INTEGER NOT NULL,
    unit_price REAL NOT NULL,
    subtotal REAL NOT NULL
);

-- Reviews
CREATE TABLE IF NOT EXISTS reviews (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    product_id INTEGER NOT NULL REFERENCES products(id),
    user_id INTEGER NOT NULL REFERENCES users(id),
    rating INTEGER NOT NULL CHECK(rating BETWEEN 1 AND 5),
    title TEXT,
    content TEXT,
    is_approved INTEGER DEFAULT 0,
    created_at TEXT DEFAULT (datetime('now'))
);

-- ============================================================
-- Sample Data
-- ============================================================

-- Categories
INSERT INTO categories (name, description, parent_id, sort_order) VALUES
('Electronics', 'Electronic devices and accessories', NULL, 1),
('Computers', 'Desktop and laptop computers', 1, 2),
('Smartphones', 'Mobile phones and tablets', 1, 3),
('Clothing', 'Apparel and fashion items', NULL, 4),
('Men''s Clothing', 'Clothing for men', 4, 5),
('Women''s Clothing', 'Clothing for women', 4, 6),
('Home & Garden', 'Home improvement and garden supplies', NULL, 7),
('Books', 'Books and publications', NULL, 8);

-- Suppliers
INSERT INTO suppliers (code, name, contact_person, phone, email, address, payment_terms) VALUES
('SUP-001', 'TechSource International', 'Zhang Wei', '13800138001', 'zhangwei@techsource.com', 'Shenzhen, China', 'net30'),
('SUP-002', 'GarmentPro Trading', 'Li Na', '13900139002', 'lina@garmentpro.com', 'Guangzhou, China', 'net45'),
('SUP-003', 'Digital World Co.', 'Wang Fang', '13700137003', 'wangfang@digitalworld.com', 'Beijing, China', 'net30'),
('SUP-004', 'BookMaster Distribution', 'Chen Lei', '13600136004', 'chenlei@bookmaster.com', 'Shanghai, China', 'net60');

-- Products
INSERT INTO products (sku, name, description, category_id, unit_price, cost_price, unit_weight) VALUES
('ELEC-LAP-001', 'ThinkPad X1 Carbon Gen 11', '14" business laptop, Intel i7, 16GB RAM, 512GB SSD', 2, 1599.00, 1200.00, 1.12),
('ELEC-LAP-002', 'MacBook Pro 14" M3', 'Apple M3 chip, 18GB RAM, 512GB SSD', 2, 1999.00, 1500.00, 1.60),
('ELEC-PHN-001', 'iPhone 15 Pro Max', '256GB storage, titanium finish', 3, 1199.00, 850.00, 0.22),
('ELEC-PHN-002', 'Samsung Galaxy S24 Ultra', '512GB, with S Pen', 3, 1299.00, 920.00, 0.23),
('ELEC-PHN-003', 'Google Pixel 8 Pro', '128GB, obsidian color', 3, 999.00, 700.00, 0.21),
('CLTH-MEN-001', 'Classic Fit Oxford Shirt', 'White, 100% cotton, long sleeve', 5, 69.00, 35.00, 0.30),
('CLTH-MEN-002', 'Slim Fit Chino Pants', 'Navy blue, stretch cotton blend', 5, 89.00, 42.00, 0.45),
('CLTH-WMN-001', 'Floral Summer Dress', 'Polyester blend, knee-length', 6, 79.00, 38.00, 0.25),
('CLTH-WMN-002', 'Cashmere Blend Sweater', 'Light gray, merino wool blend', 6, 129.00, 65.00, 0.35),
('HOME-KIT-001', 'Stainless Steel Cookware Set', '10-piece set, dishwasher safe', 7, 249.00, 140.00, 4.50),
('HOME-KIT-002', 'Robot Vacuum Cleaner', 'Lidar navigation, 5000Pa suction', 7, 499.00, 310.00, 3.20),
('BOOK-TEC-001', 'Designing Data-Intensive Applications', 'By Martin Kleppmann, OReilly Media', 8, 45.00, 22.00, 0.70),
('BOOK-TEC-002', 'Clean Architecture', 'By Robert C. Martin, Prentice Hall', 8, 38.00, 18.00, 0.55),
('BOOK-FIC-001', 'Three-Body Problem', 'By Liu Cixin, sci-fi novel', 8, 18.00, 8.00, 0.40);

-- Inventory
INSERT INTO inventory (product_id, warehouse_code, quantity, min_stock, max_stock) VALUES
(1, 'WH-001', 45, 10, 200),
(2, 'WH-001', 30, 10, 150),
(3, 'WH-001', 120, 20, 300),
(4, 'WH-001', 60, 15, 200),
(5, 'WH-001', 80, 15, 200),
(6, 'WH-002', 200, 50, 500),
(7, 'WH-002', 150, 30, 400),
(8, 'WH-002', 180, 40, 400),
(9, 'WH-002', 75, 20, 200),
(10, 'WH-003', 40, 10, 100),
(11, 'WH-003', 25, 5, 80),
(12, 'WH-003', 300, 50, 600),
(13, 'WH-003', 250, 50, 500),
(14, 'WH-003', 500, 100, 1000);

-- Users
INSERT INTO users (username, email, full_name, phone, role) VALUES
('admin', 'admin@example.com', 'System Administrator', '13800000001', 'admin'),
('manager1', 'manager1@example.com', 'Alice Wang', '13800000002', 'manager'),
('customer1', 'customer1@example.com', 'Bob Zhang', '13800000003', 'customer'),
('customer2', 'customer2@example.com', 'Carol Li', '13800000004', 'customer'),
('customer3', 'customer3@example.com', 'David Chen', '13800000005', 'customer'),
('customer4', 'customer4@example.com', 'Eve Liu', '13800000006', 'customer');

-- Orders
INSERT INTO orders (order_no, user_id, status, total_amount, discount_amount, shipping_address, notes) VALUES
('ORD-2024-0001', 3, 'delivered', 1718.00, 50.00, 'Rm 101, Bldg A, Shanghai', 'Express delivery preferred'),
('ORD-2024-0002', 3, 'shipped', 1299.00, 0.00, 'Rm 101, Bldg A, Shanghai', NULL),
('ORD-2024-0003', 4, 'delivered', 316.00, 10.00, 'Unit 5, Beijing', 'Leave at front desk'),
('ORD-2024-0004', 4, 'cancelled', 0.00, 0.00, 'Unit 5, Beijing', 'Customer requested cancellation'),
('ORD-2024-0005', 5, 'pending', 1999.00, 100.00, 'Villa 8, Shenzhen', 'Gift wrapping please'),
('ORD-2024-0006', 5, 'confirmed', 45.00, 0.00, 'Villa 8, Shenzhen', NULL),
('ORD-2024-0007', 6, 'delivered', 587.00, 20.00, 'Apt 12, Guangzhou', NULL);

-- Order Items
INSERT INTO order_items (order_id, product_id, quantity, unit_price, subtotal) VALUES
(1, 1, 1, 1599.00, 1599.00),
(1, 12, 1, 45.00, 45.00),
(1, 14, 1, 18.00, 18.00),
(2, 4, 1, 1299.00, 1299.00),
(3, 11, 1, 249.00, 249.00),
(3, 6, 1, 69.00, 69.00),
(5, 2, 1, 1999.00, 1999.00),
(6, 12, 1, 45.00, 45.00),
(7, 3, 1, 499.00, 499.00),
(7, 13, 1, 38.00, 38.00),
(7, 7, 1, 89.00, 89.00);

-- Reviews
INSERT INTO reviews (product_id, user_id, rating, title, content, is_approved) VALUES
(1, 3, 5, 'Excellent laptop', 'Fast, lightweight, great battery life. Perfect for business.', 1),
(1, 5, 4, 'Good but pricey', 'Very good build quality, but a bit expensive.', 1),
(3, 4, 5, 'Best phone ever', 'The camera is incredible. Battery lasts all day.', 1),
(3, 5, 3, 'Good but heavy', 'Great features but heavier than expected.', 1),
(6, 3, 5, 'Perfect fit', 'True to size, comfortable fabric.', 1),
(7, 6, 4, 'Nice pants', 'Good quality chinos, color matches photos.', 1),
(11, 4, 5, 'Great cookware set', 'Even heat distribution, easy to clean.', 0),
(12, 6, 4, 'Must-read classic', 'Everyone should read this, very insightful.', 1),
(14, 3, 5, 'Masterpiece', 'One of the best sci-fi novels ever written.', 1);
