--a. Truncate remote tables
BEGIN
    -- Disable all foreign key constraints
    FOR c IN (
        SELECT table_name, constraint_name
        FROM user_constraints
        WHERE constraint_type = 'R'
    ) LOOP
        EXECUTE IMMEDIATE
            'ALTER TABLE "' || c.table_name ||
            '" DISABLE CONSTRAINT "' || c.constraint_name || '"';
    END LOOP;

    -- Truncate all tables
    FOR t IN (
        SELECT table_name
        FROM user_tables
    ) LOOP
        EXECUTE IMMEDIATE
            'TRUNCATE TABLE "' || t.table_name || '"';
    END LOOP;

    -- Re-enable all foreign key constraints
    FOR c IN (
        SELECT table_name, constraint_name
        FROM user_constraints
        WHERE constraint_type = 'R'
    ) LOOP
        EXECUTE IMMEDIATE
            'ALTER TABLE "' || c.table_name ||
            '" ENABLE CONSTRAINT "' || c.constraint_name || '"';
    END LOOP;
END;
/


sudo aws s3 sync s3://oracle-csv-files/CTL/ /opt/oracle/import/ctl/
sudo aws s3 sync s3://oracle-csv-files/CSV/ /opt/oracle/import/csv/


-- Sanitise files:

a. remove fractional seconds from every timestamp
find /opt/oracle/import/csv -type f -name "*.csv" | while read f; do
    echo "Processing: $(basename "$f")"
    sed -E -i 's/([0-9]{4}-[0-9]{2}-[0-9]{2} [0-9]{2}:[0-9]{2}:[0-9]{2})\.[0-9]{1,6}/\1/g' "$f"
done

b. removes fractional seconds from every timestamp
find /opt/oracle/import/ctl -type f -name "*.ctl" -exec \
sed -E -i 's/TIMESTAMP "YYYY-MM-DD HH24:MI:SS\.FF6"/TIMESTAMP "YYYY-MM-DD HH24:MI:SS"/g' {} +

grep -m1 '202' /opt/oracle/import/csv/BARCODES.csv
grep -m1 '202' /opt/oracle/import/csv/PAYMENTS.csv

c. handle clob
find /opt/oracle/import/ctl -type f -name "*.ctl" -exec \
sed -E -i 's/"DESCRIPTION",/"DESCRIPTION" CHAR\(32767\),/g' {} +

INSERT INTO KIOSKS (KIOSKID,DESCRIPTION)
VALUES ('712AA66CFD514BC4B958FDD03281050E','XDRIVE LAKATAMIA');

INSERT INTO CATEGORIES (UUID, DESCRIPTION, KIOSKID)
VALUES (SYS_GUID(), 'DEFAULT 0 VAT', '712AA66CFD514BC4B958FDD03281050E');

INSERT INTO CATEGORIES (UUID, DESCRIPTION, KIOSKID)
VALUES (SYS_GUID(), 'DEFAULT 3 VAT', '712AA66CFD514BC4B958FDD03281050E');

INSERT INTO CATEGORIES (UUID, DESCRIPTION, KIOSKID)
VALUES (SYS_GUID(), 'DEFAULT 5 VAT', '712AA66CFD514BC4B958FDD03281050E');

INSERT INTO CATEGORIES (UUID, DESCRIPTION, KIOSKID)
VALUES (SYS_GUID(), 'DEFAULT 19 VAT', '712AA66CFD514BC4B958FDD03281050E');


database  export  import  load.sh  oradata
$ pwd
/opt/oracle/import

./load.sh
#!/bin/bash

# -----------------------------------------------------------------------------
# Oracle SQL*Loader Batch Import
# -----------------------------------------------------------------------------

#!/bin/bash

###############################################################################
# Oracle KIOSK Migration Loader
###############################################################################

CONTAINER="oracle-free"

USERNAME="kiosk"
PASSWORD=""
SERVICE="//localhost:1521/FREEPDB1"

CONTROL_DIR="/opt/oracle/import/ctl"
LOG_DIR="/opt/oracle/export"

FAILED_FILE="${LOG_DIR}/failed_tables.txt"

rm -f "$FAILED_FILE"

###############################################################################

load_table () {

    TABLE="$1"

    echo
    echo "============================================================"
    echo "Loading $TABLE"
    echo "============================================================"

    START=$(date +%s)

    sudo docker exec "$CONTAINER" \
        sqlldr \
        userid="${USERNAME}/${PASSWORD}@${SERVICE}" \
        control="${CONTROL_DIR}/${TABLE}.ctl" \
        log="${LOG_DIR}/${TABLE}.log" \
        bad="${LOG_DIR}/${TABLE}.bad" \
        discard="${LOG_DIR}/${TABLE}.dsc"

    RC=$?

    END=$(date +%s)

    if [ $RC -eq 0 ]; then

        echo "SUCCESS ($((END-START)) sec)"

    else

        echo "FAILED ($((END-START)) sec)"
        echo "$TABLE" >> "$FAILED_FILE"

    fi

}

###############################################################################
# Load every CTL file automatically
###############################################################################

for ctl in "$CONTROL_DIR"/*.ctl
do

    TABLE=$(basename "$ctl" .ctl)

    load_table "$TABLE"

done

###############################################################################
# Summary
###############################################################################

echo
echo "============================================================"
echo "Migration Finished"
echo "============================================================"

if [ -f "$FAILED_FILE" ]; then

    echo
    echo "FAILED TABLES:"
    cat "$FAILED_FILE"

else

    echo
    echo "ALL TABLES LOADED SUCCESSFULLY."

fi

echo
echo "Logs are located in:"
echo "$LOG_DIR"
echo


-- . Indexes (after loading)
--------------------------------------------------------------------------------
-- PRODUCTS
--------------------------------------------------------------------------------

CREATE INDEX IDX_PRODUCTS_KIOSK_UPDATED
ON PRODUCTS(KIOSKID, UPDATED_AT);

CREATE INDEX IDX_PRODUCTS_CATEGORY
ON PRODUCTS(CATEGORY_ID);

CREATE INDEX IDX_PRODUCTS_SUPPLIER
ON PRODUCTS(SUPPLIER_ID);

CREATE INDEX IDX_PRODUCTS_VATTYPE
ON PRODUCTS(VATTYPE_ID);

--------------------------------------------------------------------------------
-- BARCODES
--------------------------------------------------------------------------------

CREATE INDEX IDX_BARCODES_PRODUCT
ON BARCODES(PRODUCT_UUID);

CREATE INDEX IDX_BARCODES_KIOSK_UPDATED
ON BARCODES(KIOSKID, UPDATED_AT);

--------------------------------------------------------------------------------
-- RECEIPTS
--------------------------------------------------------------------------------

CREATE INDEX IDX_RECEIPTS_KIOSK_UPDATED
ON RECEIPTS(KIOSKID, UPDATED_AT);

CREATE INDEX IDX_RECEIPTS_KIOSK_CREATED
ON RECEIPTS(KIOSKID, CREATED_ON);

CREATE INDEX IDX_RECEIPTS_USER_CREATED
ON RECEIPTS(CREATED_BY, CREATED_ON);

--------------------------------------------------------------------------------
-- RECEIPTS_DET
--------------------------------------------------------------------------------

CREATE INDEX IDX_RECEIPTSDET_KIOSK_UPDATED
ON RECEIPTS_DET(KIOSKID, UPDATED_AT);

CREATE INDEX IDX_RECEIPTSDET_RECEIPT_UUID
ON RECEIPTS_DET(RECEIPT_UUID);

CREATE INDEX IDX_RECEIPTSDET_PRODUCT_UUID
ON RECEIPTS_DET(PRODUCT_UUID);

--------------------------------------------------------------------------------
-- INVOICES
--------------------------------------------------------------------------------

CREATE INDEX IDX_INVOICES_KIOSK_UPDATED
ON INVOICES(KIOSKID, UPDATED_AT);

CREATE INDEX IDX_INVOICES_DATE
ON INVOICES(INV_DATE);

--------------------------------------------------------------------------------
-- INVOICES_DET
--------------------------------------------------------------------------------

CREATE INDEX IDX_INVOICESDET_INVUUID
ON INVOICES_DET(INV_UUID);

CREATE INDEX IDX_INVOICESDET_PRODUCT
ON INVOICES_DET(PRODUCT_UUID);

--------------------------------------------------------------------------------
-- CATEGORIES
--------------------------------------------------------------------------------

CREATE INDEX IDX_CATEGORIES_KIOSK_UPDATED
ON CATEGORIES(KIOSKID, UPDATED_AT);

--------------------------------------------------------------------------------
-- SUPPLIERS
--------------------------------------------------------------------------------

CREATE INDEX IDX_SUPPLIERS_KIOSK_UPDATED
ON SUPPLIERS(KIOSKID, UPDATED_AT);

--------------------------------------------------------------------------------
-- VAT_TYPES
--------------------------------------------------------------------------------

CREATE INDEX IDX_VATTYPES_KIOSK_UPDATED
ON VAT_TYPES(KIOSKID, UPDATED_AT);

--------------------------------------------------------------------------------
-- PAYMENTS
--------------------------------------------------------------------------------

CREATE INDEX IDX_PAYMENTS_USER_CREATED
ON PAYMENTS(CREATED_BY, CREATED_ON);

CREATE INDEX IDX_PAYMENTS_KIOSK_UPDATED
ON PAYMENTS(KIOSKID, UPDATED_AT);

--------------------------------------------------------------------------------
-- SESSIONS
--------------------------------------------------------------------------------

CREATE INDEX IDX_SESSIONS_USER_LOGIN
ON SESSIONS(USER_ID, KIOSKID, LOGIN_WHEN);

--------------------------------------------------------------------------------
-- BUTTONS
--------------------------------------------------------------------------------

CREATE INDEX IDX_BTN_POS1_DET_PRODUCT
ON BTN_POS1_DET(PRODUCT_UUID);

CREATE INDEX IDX_BTN_POS1_DET_KIOSK_SEQ
ON BTN_POS1_DET(KIOSKID, SEQNO);


CREATE INDEX IDX_RECEIPTS_KIOSK_CREATED
ON RECEIPTS(KIOSKID, CREATED_ON);

CREATE INDEX IDX_RECEIPTS_UUID
ON RECEIPTS(UUID);

CREATE INDEX IDX_RECEIPTSDET_RECEIPT_UUID
ON RECEIPTS_DET(RECEIPT_UUID);

CREATE INDEX IDX_RECEIPTSDET_KIOSK_UPDATED
ON RECEIPTS_DET(KIOSKID, UPDATED_AT);


--------------------------------------------------------------------------------
-- Rebuild all indexes owned by KIOSK
--------------------------------------------------------------------------------

BEGIN
    FOR r IN
    (
        SELECT index_name
        FROM user_indexes
        WHERE status <> 'UNUSABLE'
    )
    LOOP
        BEGIN
            EXECUTE IMMEDIATE
                'ALTER INDEX "' || r.index_name || '" REBUILD ONLINE';
        EXCEPTION
            WHEN OTHERS THEN
                -- ONLINE not supported (Standard Edition etc.)
                EXECUTE IMMEDIATE
                    'ALTER INDEX "' || r.index_name || '" REBUILD';
        END;
    END LOOP;
END;
/

--------------------------------------------------------------------------------
-- Flush monitoring information
--------------------------------------------------------------------------------

BEGIN
    DBMS_STATS.FLUSH_DATABASE_MONITORING_INFO;
END;
/

--------------------------------------------------------------------------------
-- Gather fresh optimizer statistics for all tables and indexes
--------------------------------------------------------------------------------

BEGIN

    DBMS_STATS.GATHER_SCHEMA_STATS
    (
        ownname          => 'KIOSK',
        estimate_percent => DBMS_STATS.AUTO_SAMPLE_SIZE,
        method_opt       => 'FOR ALL COLUMNS SIZE AUTO',
        cascade          => TRUE,
        degree           => DBMS_STATS.AUTO_DEGREE,
        options          => 'GATHER',
        no_invalidate    => FALSE
    );

END;
/

--------------------------------------------------------------------------------
-- Verify statistics
--------------------------------------------------------------------------------

SELECT
    table_name,
    num_rows,
    last_analyzed
FROM user_tables
ORDER BY table_name;

SELECT
    index_name,
    last_analyzed
FROM user_indexes
ORDER BY index_name;



Expand storage
==============

1. verify linux sees the larger disk
lsblk


2. Install growpart (if you don't already have it)
sudo apt update
sudo apt install -y cloud-guest-utils

3. Expand partition 1
sudo growpart /dev/nvme0n1 1

Expected output is similar to:

CHANGED: partition=1 start=... old:... new:...

4. Expand the ext4 filesystem
sudo resize2fs /dev/nvme0n1p1

5. Verify
df -h

You should now see something close to:

Filesystem       Size  Used Avail Use%
/dev/root         34G   24G   10G   70%