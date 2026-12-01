BEGIN TRANSACTION;
CREATE TABLE warehouses(id INTEGER PRIMARY KEY, name VARCHAR NOT NULL, x DOUBLE, y DOUBLE, capacity DOUBLE, shift_end DOUBLE);
CREATE TABLE deliveries(id INTEGER PRIMARY KEY, name VARCHAR NOT NULL, x DOUBLE, y DOUBLE, demand DOUBLE, ready DOUBLE, due DOUBLE, service DOUBLE, priority INTEGER CHECK(priority BETWEEN 1 AND 3));
INSERT INTO warehouses VALUES (-1,'West warehouse',0,0,10,240),(-2,'East warehouse',24,0,10,240);
INSERT INTO deliveries VALUES
(1,'Riverside',3,5,2,0,70,6,3), (2,'Campus',6,11,2,15,100,6,2),
(3,'Old Town',10,4,3,0,100,8,3), (4,'Gardens',13,13,1,30,135,5,1),
(5,'Central',18,6,2,0,90,7,3), (6,'Harbor',21,13,2,20,140,6,2),
(7,'Industrial',27,8,1,0,100,5,1), (8,'Hilltop',29,15,2,40,170,6,2),
(9,'North',15,21,2,35,190,8,1);
CREATE VIEW locations AS SELECT id,name,x,y FROM warehouses UNION ALL SELECT id,name,x,y FROM deliveries;
CREATE TABLE distances AS SELECT a.id AS from_id,b.id AS to_id,sqrt(pow(a.x-b.x,2)+pow(a.y-b.y,2)) AS km,sqrt(pow(a.x-b.x,2)+pow(a.y-b.y,2))/0.55 AS minutes FROM locations a CROSS JOIN locations b;
CREATE TABLE metadata(key VARCHAR PRIMARY KEY,value VARCHAR);
INSERT INTO metadata VALUES ('origin','Synthetic teaching data; not actual roads or client records'),('units','km; minutes from shift start; cargo units; symbolic cost units'),('variant','9'),('cost','2*km + 0.12*duration + priority_weight*SUM(priority*service_start) + 40 per used vehicle');
COMMIT;
