-- Gán ảnh online (Wikimedia Commons, hotlink-safe) cho đồ uống.
-- Idempotent: chạy lại nhiều lần cho cùng kết quả.
SET NOCOUNT ON;

UPDATE drinks SET image = N'https://commons.wikimedia.org/wiki/Special:FilePath/Iced%20Coffee%20(Unsplash).jpg?width=400' WHERE name = N'Cà phê đen';
UPDATE drinks SET image = N'https://commons.wikimedia.org/wiki/Special:FilePath/Cafe%20Latte.jpg?width=400' WHERE name = N'Cà phê sữa';
UPDATE drinks SET image = N'https://commons.wikimedia.org/wiki/Special:FilePath/B%E1%BA%A1c%20x%E1%BB%89u%20%C4%91%C3%A1.png?width=400' WHERE name = N'Bạc xỉu';
UPDATE drinks SET image = N'https://commons.wikimedia.org/wiki/Special:FilePath/Peach%20iced%20tea.jpg?width=400' WHERE name = N'Trà đào cam sả';
UPDATE drinks SET image = N'https://commons.wikimedia.org/wiki/Special:FilePath/Lychee%20tea.jpg?width=400' WHERE name = N'Trà vải';
UPDATE drinks SET image = N'https://commons.wikimedia.org/wiki/Special:FilePath/Lemon%20Iced%20Tea%201.JPG?width=400' WHERE name = N'Trà chanh';
UPDATE drinks SET image = N'https://commons.wikimedia.org/wiki/Special:FilePath/Avocado%20shake.jpg?width=400' WHERE name = N'Sinh tố bơ';
UPDATE drinks SET image = N'https://commons.wikimedia.org/wiki/Special:FilePath/Mango%20smoothie%20homemade.jpg?width=400' WHERE name = N'Sinh tố xoài';
UPDATE drinks SET image = N'https://commons.wikimedia.org/wiki/Special:FilePath/Strawberry%20smoothie.jpg?width=400' WHERE name = N'Sinh tố dâu';
UPDATE drinks SET image = N'https://commons.wikimedia.org/wiki/Special:FilePath/Orange%20juice%20(Unsplash).jpg?width=400' WHERE name = N'Nước ép cam';
UPDATE drinks SET image = N'https://commons.wikimedia.org/wiki/Special:FilePath/Watermelon%20juice%20in%20a%20glass.jpg?width=400' WHERE name = N'Nước ép dưa hấu';
UPDATE drinks SET image = N'https://commons.wikimedia.org/wiki/Special:FilePath/Matcha%20green%20tea%20latte%20art.jpg?width=400' WHERE name = N'Matcha đá xay';
UPDATE drinks SET image = N'https://commons.wikimedia.org/wiki/Special:FilePath/Chocolate%20Milkshake.jpg?width=400' WHERE name = N'Cookie đá xay';
UPDATE drinks SET image = N'https://commons.wikimedia.org/wiki/Special:FilePath/Iced%20Mocha%20-%20Ikigai%202025-07-11.jpg?width=400' WHERE name = N'Cacao đá xay';
