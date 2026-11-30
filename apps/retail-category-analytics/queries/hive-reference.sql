-- Reference HiveQL for the supplied handout and variant 9.
-- Not executed by Retail Lens: the teacher approved C# / DuckDB equivalents.
-- Use a configured Hive installation and convert the input CSV before assigning
-- an ORC/Parquet table location. Raw CSV is not an ORC file.
CREATE DATABASE IF NOT EXISTS retail;
CREATE TABLE IF NOT EXISTS retail.sales_orc (
 transaction_id STRING, store_id STRING, product_id STRING,
 quantity INT, amount DECIMAL(18,2), customer_id STRING, event_ts TIMESTAMP
) PARTITIONED BY (sales_date STRING) STORED AS ORC;

CREATE TABLE IF NOT EXISTS retail.products (
 product_id STRING, category STRING, name STRING
) STORED AS PARQUET;
-- Load the unique product catalog into this table through a proper staging
-- table or explicit INSERT. The supplied catalog is a JSON ARRAY, not JSONL.

-- Variant 9: join, then aggregate categories.
SELECT p.category, SUM(s.quantity) AS units, SUM(s.amount) AS revenue,
 COUNT(DISTINCT s.transaction_id) AS receipts,
 COUNT(DISTINCT s.customer_id) AS unique_customers
FROM retail.sales_orc s JOIN retail.products p ON s.product_id=p.product_id
GROUP BY p.category ORDER BY revenue DESC,p.category;

-- The handout's daily aggregate is actually at day/store/product grain.
CREATE TABLE IF NOT EXISTS retail.daily_store_product (
 store_id STRING,product_id STRING,total_quantity BIGINT,
 total_amount DECIMAL(18,2),unique_customers BIGINT
) PARTITIONED BY (sales_date STRING) STORED AS ORC;

INSERT OVERWRITE TABLE retail.daily_store_product PARTITION(sales_date='2025-09-30')
SELECT store_id,product_id,SUM(quantity),SUM(amount),COUNT(DISTINCT customer_id)
FROM retail.sales_orc WHERE sales_date='2025-09-30'
GROUP BY store_id,product_id;

SELECT p.category,s.product_id,SUM(s.amount) AS total_amount
FROM retail.sales_orc s JOIN retail.products p ON s.product_id=p.product_id
WHERE s.sales_date BETWEEN '2025-09-01' AND '2025-09-30'
GROUP BY p.category,s.product_id ORDER BY total_amount DESC,s.product_id LIMIT 10;

WITH daily AS (
 SELECT sales_date,store_id,SUM(amount) AS daily_sales
 FROM retail.sales_orc GROUP BY sales_date,store_id
)
SELECT sales_date,store_id,daily_sales,
 AVG(daily_sales) OVER(PARTITION BY store_id ORDER BY sales_date
 ROWS BETWEEN 6 PRECEDING AND CURRENT ROW) AS rolling_7_rows_average
FROM daily ORDER BY store_id,sales_date;
