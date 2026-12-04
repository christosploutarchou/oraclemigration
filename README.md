# kiosk

User action
   ↓
SQLite (always write here first)
   ↓
Sync service
   ↓
Oracle RDS (eventual consistency)

App Starts
    |
    +-- Open SQLite
    |
    +-- Create Tables If Needed
    |
    +-- Oracle Reachable?
           |
           +-- Yes
           |      |
           |      +-- First Run?
           |              |
           |              +-- Full Download
           |              |
           |              +-- No -> Incremental Sync
           |
           +-- No
                  |
                  +-- Use Existing SQLite Data


SQLITE MIGRATION STEPS:

a. C:/sqlite.txt
b. 
CREATE TABLE KIOSK 
(
  KIOSKID VARCHAR2(32) PRIMARY KEY,
  DESCRIPTION VARCHAR2(32)
);

c. ALTER TABLE GLOBAL_PARAMS
ADD (
    KIOSKID VARCHAR2(32),
    CONSTRAINT GP_FK_KIOSKID
        FOREIGN KEY (KIOSKID)
        REFERENCES KIOSK (KIOSKID)
);

ALTER TABLE GLOBAL_PARAMS
ADD UPDATED_AT TIMESTAMP DEFAULT CURRENT_TIMESTAMP;


d. ALTER TABLE USERS
ADD (
    KIOSKID VARCHAR2(32),
    CONSTRAINT USERS_FK_KIOSKID
        FOREIGN KEY (KIOSKID)
        REFERENCES KIOSK (KIOSKID)
);

ALTER TABLE USERS
ADD UPDATED_AT TIMESTAMP DEFAULT CURRENT_TIMESTAMP;

e. ALTER TABLE SESSIONS
ADD (
    KIOSKID VARCHAR2(32),
    CONSTRAINT SESSIONS_FK_KIOSKID
        FOREIGN KEY (KIOSKID)
        REFERENCES KIOSK (KIOSKID)
);

ALTER TABLE SESSIONS
ADD UPDATED_AT TIMESTAMP DEFAULT CURRENT_TIMESTAMP;

f. ALTER TABLE LOTTERY
ADD (
    KIOSKID VARCHAR2(32),
    CONSTRAINT LOTTERY_FK_KIOSKID
        FOREIGN KEY (KIOSKID)
        REFERENCES KIOSK (KIOSKID)
);

ALTER TABLE LOTTERY
ADD UPDATED_AT TIMESTAMP DEFAULT CURRENT_TIMESTAMP;



h. ALTER TABLE VAT_TYPES
ADD (
    KIOSKID VARCHAR2(32),
    CONSTRAINT VAT_TYPES_FK_KIOSKID
        FOREIGN KEY (KIOSKID)
        REFERENCES KIOSK (KIOSKID)
);

ALTER TABLE VAT_TYPES
ADD UPDATED_AT TIMESTAMP DEFAULT CURRENT_TIMESTAMP;

-- PRODUCTS
ALTER TABLE PRODUCTS
ADD (
    KIOSKID VARCHAR2(32),
    CONSTRAINT PRODUCTS_FK_KIOSKID
        FOREIGN KEY (KIOSKID)
        REFERENCES KIOSK (KIOSKID)
);

ALTER TABLE PRODUCTS
ADD UPDATED_AT TIMESTAMP DEFAULT CURRENT_TIMESTAMP;

ALTER TABLE PRODUCTS
ADD UUID VARCHAR2(32);

UPDATE PRODUCTS
SET UUID = LOWER(RAWTOHEX(SYS_GUID()))
WHERE UUID IS NULL;

COMMIT;

ALTER TABLE PRODUCTS
MODIFY UUID NOT NULL;

ALTER TABLE PRODUCTS
ADD CONSTRAINT PRODUCTS_UUID_UK
UNIQUE (UUID);

ALTER TABLE BARCODES
ADD (
    KIOSKID VARCHAR2(32),
    CONSTRAINT BARCODES_FK_KIOSKID
        FOREIGN KEY (KIOSKID)
        REFERENCES KIOSK (KIOSKID)
);

-- BARCODES
ALTER TABLE BARCODES
ADD UPDATED_AT TIMESTAMP DEFAULT CURRENT_TIMESTAMP;

ALTER TABLE BARCODES
ADD PRODUCT_UUID VARCHAR2(32);

MERGE INTO barcodes b
USING (
    SELECT serno, uuid
    FROM products
) p
ON (b.product_serno = p.serno)
WHEN MATCHED THEN
    UPDATE SET b.product_uuid = p.uuid
    WHERE b.product_uuid IS NULL;

COMMIT;

ALTER TABLE BARCODES
ADD CONSTRAINT BARCODES_FK_PRODUCT_UUID
FOREIGN KEY (PRODUCT_UUID)
REFERENCES PRODUCTS(UUID);

CREATE INDEX IDX_BARCODES_PRODUCT_UUID
ON BARCODES(PRODUCT_UUID);

--
--TODO: Barcodes H. Switch Primary Key

Only after ALL references are migrated.

Check:

SELECT *
FROM USER_CONSTRAINTS
WHERE R_CONSTRAINT_NAME =
(
    SELECT CONSTRAINT_NAME
    FROM USER_CONSTRAINTS
    WHERE TABLE_NAME='PRODUCTS'
    AND CONSTRAINT_TYPE='P'
);

This shows every FK referencing PRODUCTS.

When all FKs are moved:

Drop old PK:

ALTER TABLE PRODUCTS
DROP PRIMARY KEY;

Create new PK:

ALTER TABLE PRODUCTS
ADD CONSTRAINT PRODUCTS_PK
PRIMARY KEY (UUID);
I. Keep SERNO

I strongly recommend keeping:

SERNO NUMBER(10)

with a unique constraint:

ALTER TABLE PRODUCTS
ADD CONSTRAINT PRODUCTS_SERNO_UK
UNIQUE (SERNO);


DECLARE
    v_last_serno NUMBER := 0;
    v_rows       NUMBER;
BEGIN
    LOOP
        UPDATE RECEIPTS
           SET UUID = RAWTOHEX(SYS_GUID())
         WHERE SERNO > v_last_serno
           AND SERNO <= v_last_serno + 10000
           AND UUID IS NULL;

        v_rows := SQL%ROWCOUNT;

        COMMIT;

        EXIT WHEN v_rows = 0;

        v_last_serno := v_last_serno + 10000;
    END LOOP;
END;
/

--------------------------------------------------------------------------------
-- STEP 1 - Add the column
--------------------------------------------------------------------------------

ALTER TABLE RECEIPTS
ADD UPDATED_AT TIMESTAMP;

--------------------------------------------------------------------------------
-- STEP 2 - Populate in batches
--------------------------------------------------------------------------------

DECLARE
    v_rows NUMBER;
BEGIN
    LOOP

        UPDATE RECEIPTS
           SET UPDATED_AT = CREATED_ON
         WHERE ROWID IN
         (
             SELECT ROWID
             FROM RECEIPTS
             WHERE UPDATED_AT IS NULL
             AND ROWNUM <= 10000
         );

        v_rows := SQL%ROWCOUNT;

        COMMIT;

        EXIT WHEN v_rows = 0;

    END LOOP;
END;
/

--------------------------------------------------------------------------------
-- STEP 3 - Default for new rows
--------------------------------------------------------------------------------

ALTER TABLE RECEIPTS
MODIFY UPDATED_AT DEFAULT CURRENT_TIMESTAMP;

--------------------------------------------------------------------------------
-- STEP 4 - Prevent NULLs
--------------------------------------------------------------------------------

ALTER TABLE RECEIPTS
MODIFY UPDATED_AT NOT NULL;

--------------------------------------------------------------------------------
-- STEP 5 - Index for synchronization
--------------------------------------------------------------------------------

CREATE INDEX IDX_RECEIPTS_UPDATED_AT
ON RECEIPTS(UPDATED_AT);

DECLARE
    v_count NUMBER;
BEGIN

    ------------------------------------------------------------------
    -- ADD UUID COLUMN
    ------------------------------------------------------------------
    SELECT COUNT(*)
    INTO v_count
    FROM USER_TAB_COLUMNS
    WHERE TABLE_NAME = 'RECEIPTS'
    AND COLUMN_NAME = 'UUID';

    IF v_count = 0 THEN
        EXECUTE IMMEDIATE
        'ALTER TABLE RECEIPTS ADD UUID VARCHAR2(32)';
    END IF;


    ------------------------------------------------------------------
    -- POPULATE EXISTING RECEIPTS
    ------------------------------------------------------------------
    --EXECUTE IMMEDIATE
    --'
    --UPDATE RECEIPTS
     --  SET UUID = RAWTOHEX(SYS_GUID())
     --WHERE UUID IS NULL
    --';


    ------------------------------------------------------------------
    -- MAKE UUID NOT NULL
    ------------------------------------------------------------------
    EXECUTE IMMEDIATE
    '
    ALTER TABLE RECEIPTS MODIFY UUID NOT NULL
    ';


    ------------------------------------------------------------------
    -- ADD UNIQUE CONSTRAINT
    ------------------------------------------------------------------
    SELECT COUNT(*)
    INTO v_count
    FROM USER_CONSTRAINTS
    WHERE TABLE_NAME = 'RECEIPTS'
    AND CONSTRAINT_NAME = 'UK_RECEIPTS_UUID';

    IF v_count = 0 THEN

        EXECUTE IMMEDIATE
        '
        ALTER TABLE RECEIPTS
        ADD CONSTRAINT UK_RECEIPTS_UUID
        UNIQUE(UUID)
        ';

    END IF;


    ------------------------------------------------------------------
    -- ADD KIOSKID IF MISSING
    ------------------------------------------------------------------
    SELECT COUNT(*)
    INTO v_count
    FROM USER_TAB_COLUMNS
    WHERE TABLE_NAME = 'RECEIPTS'
    AND COLUMN_NAME = 'KIOSKID';

    IF v_count = 0 THEN
        EXECUTE IMMEDIATE
        '
        ALTER TABLE RECEIPTS
        ADD KIOSKID VARCHAR2(32)
        ';
    END IF;


    ------------------------------------------------------------------
    -- ADD UPDATED_AT IF MISSING
    ------------------------------------------------------------------
    SELECT COUNT(*)
    INTO v_count
    FROM USER_TAB_COLUMNS
    WHERE TABLE_NAME = 'RECEIPTS'
    AND COLUMN_NAME = 'UPDATED_AT';

    IF v_count = 0 THEN

        EXECUTE IMMEDIATE
        '
        ALTER TABLE RECEIPTS
        ADD UPDATED_AT TIMESTAMP DEFAULT CURRENT_TIMESTAMP
        ';

    END IF;


    ------------------------------------------------------------------
    -- INITIALIZE UPDATED_AT
    ------------------------------------------------------------------
    EXECUTE IMMEDIATE
    '
    UPDATE RECEIPTS
       SET UPDATED_AT = CREATED_ON
     WHERE UPDATED_AT IS NULL
    ';


    COMMIT;

END;
/

CREATE INDEX IDX_RECEIPTS_SYNC
ON RECEIPTS(KIOSKID, UPDATED_AT);

CREATE INDEX IDX_RECEIPTS_UUID
ON RECEIPTS(UUID);


-- RECEIPTS_DET
CREATE INDEX IDX_RECEIPTSDET_PRODUCT_SERNO
ON RECEIPTS_DET(PRODUCT_SERNO);

DECLARE
    v_rows NUMBER;
BEGIN
    LOOP

        UPDATE RECEIPTS_DET d
           SET PRODUCT_UUID =
               (
                   SELECT p.UUID
                     FROM PRODUCTS p
                    WHERE p.SERNO = d.PRODUCT_SERNO
               )
         WHERE ROWID IN
               (
                   SELECT ROWID
                     FROM RECEIPTS_DET
                    WHERE PRODUCT_UUID IS NULL
                      AND PRODUCT_SERNO IS NOT NULL
                      AND ROWNUM <= 10000
               );

        v_rows := SQL%ROWCOUNT;

        COMMIT;

        DBMS_LOCK.SLEEP(0.1);

        EXIT WHEN v_rows = 0;

    END LOOP;
END;
/

CREATE INDEX RECEIPTS_DET_UPDATED_AT ON RECEIPTS_DET(UPDATED_AT);

DECLARE
    v_rows NUMBER;
BEGIN
    LOOP

        UPDATE RECEIPTS_DET d
           SET UPDATED_AT = CURRENT_TIMESTAMP
         WHERE ROWID IN
               (
                   SELECT ROWID
                     FROM RECEIPTS_DET
                    WHERE UPDATED_AT IS NULL
                      AND ROWNUM <= 2000
               );

        v_rows := SQL%ROWCOUNT;

        COMMIT;

        DBMS_LOCK.SLEEP(0.1);

        EXIT WHEN v_rows = 0;

    END LOOP;
END;
/


DECLARE

    v_count NUMBER;

BEGIN

    ---------------------------------------------------------
    -- ADD RECEIPT_UUID
    ---------------------------------------------------------
    SELECT COUNT(*)
    INTO v_count
    FROM USER_TAB_COLUMNS
    WHERE TABLE_NAME='RECEIPTS_DET'
    AND COLUMN_NAME='RECEIPT_UUID';

    IF v_count = 0 THEN
        EXECUTE IMMEDIATE
        '
        ALTER TABLE RECEIPTS_DET
        ADD RECEIPT_UUID VARCHAR2(32)
        ';
    END IF;


    ---------------------------------------------------------
    -- ADD PRODUCT_UUID
    ---------------------------------------------------------
    SELECT COUNT(*)
    INTO v_count
    FROM USER_TAB_COLUMNS
    WHERE TABLE_NAME='RECEIPTS_DET'
    AND COLUMN_NAME='PRODUCT_UUID';

    IF v_count = 0 THEN
        EXECUTE IMMEDIATE
        '
        ALTER TABLE RECEIPTS_DET
        ADD PRODUCT_UUID VARCHAR2(32)
        ';
    END IF;


    ---------------------------------------------------------
    -- ADD KIOSKID
    ---------------------------------------------------------
    SELECT COUNT(*)
    INTO v_count
    FROM USER_TAB_COLUMNS
    WHERE TABLE_NAME='RECEIPTS_DET'
    AND COLUMN_NAME='KIOSKID';

    IF v_count = 0 THEN
        EXECUTE IMMEDIATE
        '
        ALTER TABLE RECEIPTS_DET
        ADD KIOSKID VARCHAR2(32)
        ';
    END IF;


    ---------------------------------------------------------
    -- ADD UPDATED_AT
    ---------------------------------------------------------
    SELECT COUNT(*)
    INTO v_count
    FROM USER_TAB_COLUMNS
    WHERE TABLE_NAME='RECEIPTS_DET'
    AND COLUMN_NAME='UPDATED_AT';

    IF v_count = 0 THEN
        EXECUTE IMMEDIATE
        '
        ALTER TABLE RECEIPTS_DET
        ADD UPDATED_AT TIMESTAMP DEFAULT CURRENT_TIMESTAMP
        ';
    END IF;


END;
/

--RECEIPTS_DET.RECEIPT.SERNO
CREATE INDEX IDX_RECEIPTSDET_RECEIPT_SERNO
ON RECEIPTS_DET(RECEIPT_SERNO);

BEGIN
    DBMS_STATS.GATHER_TABLE_STATS(USER,'RECEIPTS_DET');
END;
/

DECLARE
    v_rows NUMBER;
BEGIN
    LOOP

        UPDATE RECEIPTS_DET d
           SET (RECEIPT_UUID,KIOSKID)=
           (
               SELECT r.UUID,r.KIOSKID
               FROM RECEIPTS r
               WHERE r.SERNO=d.RECEIPT_SERNO
           )
        WHERE ROWID IN
        (
            SELECT ROWID
            FROM RECEIPTS_DET
            WHERE RECEIPT_UUID IS NULL
            AND ROWNUM<=10000
        );

        v_rows:=SQL%ROWCOUNT;

        COMMIT;

        EXIT WHEN v_rows=0;

    END LOOP;
END;
/

CREATE INDEX IDX_RECEIPTS_DET_RECEIPT_UUID
ON RECEIPTS_DET(RECEIPT_UUID);

SET SERVEROUTPUT ON SIZE UNLIMITED;

DECLARE
    c_batch_size CONSTANT PLS_INTEGER := 1000;

    v_rows      PLS_INTEGER;
    v_total     PLS_INTEGER;
    v_done      PLS_INTEGER := 0;
    v_remaining PLS_INTEGER;
BEGIN

    SELECT COUNT(*)
      INTO v_total
      FROM RECEIPTS_DET
     WHERE RECEIPT_UUID IS NULL;

    DBMS_OUTPUT.PUT_LINE('========================================');
    DBMS_OUTPUT.PUT_LINE('Starting update...');
    DBMS_OUTPUT.PUT_LINE('Rows to process : ' || TO_CHAR(v_total));
    DBMS_OUTPUT.PUT_LINE('Batch size      : ' || c_batch_size);
    DBMS_OUTPUT.PUT_LINE('========================================');

    LOOP

        UPDATE RECEIPTS_DET d
           SET RECEIPT_UUID =
               (
                   SELECT r.UUID
                     FROM RECEIPTS r
                    WHERE r.SERNO = d.RECEIPT_SERNO
               )
         WHERE d.RECEIPT_UUID IS NULL
           AND ROWID IN
               (
                   SELECT ROWID
                     FROM RECEIPTS_DET
                    WHERE RECEIPT_UUID IS NULL
                      AND ROWNUM <= c_batch_size
               );

        v_rows := SQL%ROWCOUNT;

        COMMIT;

        EXIT WHEN v_rows = 0;

        v_done := v_done + v_rows;
        v_remaining := v_total - v_done;

        DBMS_OUTPUT.PUT_LINE(
            'Processed: ' || TO_CHAR(v_done) ||
            ' | Remaining: ' || TO_CHAR(v_remaining) ||
            ' | ' || TO_CHAR(ROUND((v_done / v_total) * 100, 2)) || '%'
        );

    END LOOP;

    DBMS_OUTPUT.PUT_LINE('========================================');
    DBMS_OUTPUT.PUT_LINE('Completed successfully.');
    DBMS_OUTPUT.PUT_LINE('Total rows updated: ' || TO_CHAR(v_done));
    DBMS_OUTPUT.PUT_LINE('========================================');

END;
/



SET SERVEROUTPUT ON SIZE UNLIMITED;

DECLARE
    c_batch_size CONSTANT NUMBER := 10000;

    v_rows       NUMBER;
    v_remaining  NUMBER;
    v_exists     NUMBER;
BEGIN

    --------------------------------------------------------------------------
    -- Create index if it does not exist
    --------------------------------------------------------------------------
    SELECT COUNT(*)
      INTO v_exists
      FROM USER_INDEXES
     WHERE INDEX_NAME = 'IDX_RECEIPTSDET_PRODUCT_SERNO';

    IF v_exists = 0 THEN

        EXECUTE IMMEDIATE
        '
        CREATE INDEX IDX_RECEIPTSDET_PRODUCT_SERNO
        ON RECEIPTS_DET(PRODUCT_SERNO)
        ';

    END IF;

    --------------------------------------------------------------------------
    -- Gather statistics
    --------------------------------------------------------------------------
    DBMS_STATS.GATHER_TABLE_STATS(USER,'RECEIPTS_DET');

    --------------------------------------------------------------------------
    -- Initial remaining rows
    --------------------------------------------------------------------------
    SELECT COUNT(*)
      INTO v_remaining
      FROM RECEIPTS_DET
     WHERE PRODUCT_UUID IS NULL
       AND PRODUCT_SERNO IS NOT NULL;

    DBMS_OUTPUT.PUT_LINE('Rows remaining: ' || v_remaining);

    --------------------------------------------------------------------------
    -- Process in batches
    --------------------------------------------------------------------------
    LOOP

        UPDATE RECEIPTS_DET d
           SET PRODUCT_UUID =
               (
                   SELECT p.UUID
                     FROM PRODUCTS p
                    WHERE p.SERNO = d.PRODUCT_SERNO
               )
         WHERE ROWID IN
               (
                   SELECT ROWID
                     FROM RECEIPTS_DET
                    WHERE PRODUCT_UUID IS NULL
                      AND PRODUCT_SERNO IS NOT NULL
                      AND ROWNUM <= c_batch_size
               )
           AND EXISTS
               (
                   SELECT 1
                     FROM PRODUCTS p
                    WHERE p.SERNO = d.PRODUCT_SERNO
               );

        v_rows := SQL%ROWCOUNT;

        COMMIT;

        SELECT COUNT(*)
          INTO v_remaining
          FROM RECEIPTS_DET
         WHERE PRODUCT_UUID IS NULL
           AND PRODUCT_SERNO IS NOT NULL;

        DBMS_OUTPUT.PUT_LINE(
            TO_CHAR(SYSDATE,'HH24:MI:SS') ||
            '  Updated: ' ||
            v_rows ||
            '  Remaining: ' ||
            v_remaining);

        EXIT WHEN v_rows = 0;

        DBMS_LOCK.SLEEP(0.1);

    END LOOP;

    DBMS_OUTPUT.PUT_LINE('Finished.');

END;
/


ALTER TABLE RECEIPTS_DET
ADD UUID VARCHAR2(32);

UPDATE /*+ PARALLEL(4) */ RECEIPTS_DET
SET UUID = RAWTOHEX(SYS_GUID())
WHERE UUID IS NULL;

COMMIT;

ALTER TABLE RECEIPTS_DET
MODIFY UUID NOT NULL;

ALTER TABLE RECEIPTS_DET
ADD CONSTRAINT UK_RECEIPTS_DET_UUID
UNIQUE(UUID);

CREATE INDEX IDX_RECEIPTS_DET_UUID
ON RECEIPTS_DET(UUID);

CREATE INDEX IDX_RECEIPTSDET_RECEIPT_UUID
ON RECEIPTS_DET (RECEIPT_UUID);

BEGIN
    DBMS_STATS.GATHER_TABLE_STATS(USER,'RECEIPTS_DET');
END;
/

-- X_REPORT
ALTER TABLE X_REPORT
ADD (
    KIOSKID VARCHAR2(32),
    CONSTRAINT X_REPORT_FK_KIOSKID
        FOREIGN KEY (KIOSKID)
        REFERENCES KIOSK (KIOSKID)
);

ALTER TABLE X_REPORT
ADD UPDATED_AT TIMESTAMP DEFAULT CURRENT_TIMESTAMP;

-- Z_REPORT
ALTER TABLE Z_REPORT
ADD (
    KIOSKID VARCHAR2(32),
    CONSTRAINT Z_REPORT_FK_KIOSKID
        FOREIGN KEY (KIOSKID)
        REFERENCES KIOSK (KIOSKID)
);

ALTER TABLE Z_REPORT
ADD UPDATED_AT TIMESTAMP DEFAULT CURRENT_TIMESTAMP;

DECLARE

    v_count NUMBER;

BEGIN


    -------------------------------------------------------
    -- ADD Z_UUID COLUMN
    -------------------------------------------------------
    SELECT COUNT(*)
    INTO v_count
    FROM USER_TAB_COLUMNS
    WHERE TABLE_NAME = 'Z_REPORT'
    AND COLUMN_NAME = 'Z_UUID';


    IF v_count = 0 THEN

        EXECUTE IMMEDIATE
        '
        ALTER TABLE Z_REPORT
        ADD Z_UUID VARCHAR2(32)
        ';

    END IF;



    -------------------------------------------------------
    -- POPULATE EXISTING RECORDS
    -------------------------------------------------------
    EXECUTE IMMEDIATE
    '
    UPDATE Z_REPORT
    SET Z_UUID = RAWTOHEX(SYS_GUID())
    WHERE Z_UUID IS NULL
    ';



    -------------------------------------------------------
    -- MAKE NOT NULL
    -------------------------------------------------------
    EXECUTE IMMEDIATE
    '
    ALTER TABLE Z_REPORT
    MODIFY Z_UUID NOT NULL
    ';



    -------------------------------------------------------
    -- UNIQUE CONSTRAINT
    -------------------------------------------------------
    SELECT COUNT(*)
    INTO v_count
    FROM USER_CONSTRAINTS
    WHERE TABLE_NAME = 'Z_REPORT'
    AND CONSTRAINT_NAME = 'UK_Z_REPORT_UUID';


    IF v_count = 0 THEN

        EXECUTE IMMEDIATE
        '
        ALTER TABLE Z_REPORT
        ADD CONSTRAINT UK_Z_REPORT_UUID
        UNIQUE(Z_UUID)
        ';

    END IF;



    -------------------------------------------------------
    -- SAFETY: ADD UPDATED_AT IF MISSING
    -------------------------------------------------------
    SELECT COUNT(*)
    INTO v_count
    FROM USER_TAB_COLUMNS
    WHERE TABLE_NAME='Z_REPORT'
    AND COLUMN_NAME='UPDATED_AT';


    IF v_count = 0 THEN

        EXECUTE IMMEDIATE
        '
        ALTER TABLE Z_REPORT
        ADD UPDATED_AT TIMESTAMP DEFAULT CURRENT_TIMESTAMP
        ';

    END IF;


    COMMIT;


END;
/

-- BOXBARCODES
ALTER TABLE BOXBARCODES
ADD (
    KIOSKID VARCHAR2(32),
    CONSTRAINT BOXBARCODES_FK_KIOSKID
        FOREIGN KEY (KIOSKID)
        REFERENCES KIOSK (KIOSKID)
);

ALTER TABLE BOXBARCODES
ADD UPDATED_AT TIMESTAMP DEFAULT CURRENT_TIMESTAMP;

ALTER TABLE BOXBARCODES ADD PRODUCT_UUID VARCHAR2(32;

-- ADD PRODUCT_UUID
BEGIN 
        ------------------------------------------------------------------
        -- Add PRODUCT_UUID column
        ------------------------------------------------------------------
        BEGIN
            EXECUTE IMMEDIATE
                'ALTER TABLE BOXBARCODES
                 ADD (PRODUCT_UUID VARCHAR2(32))';
        EXCEPTION
            WHEN OTHERS THEN
                IF SQLCODE <> -1430 THEN -- column already exists
                    RAISE;
                END IF;
        END;

        ------------------------------------------------------------------
        -- Populate PRODUCT_UUID
        ------------------------------------------------------------------
        EXECUTE IMMEDIATE
            'UPDATE BOXBARCODES d
               SET PRODUCT_UUID =
                   (
                       SELECT p.UUID
                         FROM PRODUCTS p
                        WHERE p.SERNO = d.PRODUCT_SERNO
                   )
             WHERE PRODUCT_SERNO IS NOT NULL';

        ------------------------------------------------------------------
        -- Create index
        ------------------------------------------------------------------
        BEGIN
            EXECUTE IMMEDIATE
                'CREATE INDEX BOXBARCODES_PRODUCT_UUID
                   ON BOXBARCODES(PRODUCT_UUID)';
        EXCEPTION
            WHEN OTHERS THEN
                IF SQLCODE <> -955 THEN -- index already exists
                    RAISE;
                END IF;
        END;

        ------------------------------------------------------------------
        -- Foreign key
        ------------------------------------------------------------------
        BEGIN
            EXECUTE IMMEDIATE
                'ALTER TABLE BOXBARCODES
                 ADD CONSTRAINT BOXBARCODES_FK_PRODUCT_UUID
                 FOREIGN KEY (PRODUCT_UUID)
                 REFERENCES PRODUCTS(UUID)';
        EXCEPTION
            WHEN OTHERS THEN
                IF SQLCODE <> -2261 THEN
                    RAISE;
                END IF;
        END;

    COMMIT;

END;
/

-- SUPPLIERS 
ALTER TABLE SUPPLIERS
ADD (
    KIOSKID VARCHAR2(32),
    CONSTRAINT SUPPLIERS_FK_KIOSKID
        FOREIGN KEY (KIOSKID)
        REFERENCES KIOSK (KIOSKID)
);

ALTER TABLE SUPPLIERS ADD ISDELETED NUMBER(1,0) DEFAULT 0;

ALTER TABLE SUPPLIERS
ADD UPDATED_AT TIMESTAMP DEFAULT CURRENT_TIMESTAMP;

k. ALTER TABLE CATEGORIES
ADD (
    KIOSKID VARCHAR2(32),
    CONSTRAINT CATEGORIES_FK_KIOSKID
        FOREIGN KEY (KIOSKID)
        REFERENCES KIOSK (KIOSKID)
);

ALTER TABLE CATEGORIES
ADD UPDATED_AT TIMESTAMP DEFAULT CURRENT_TIMESTAMP;


INSERT INTO CATEGORIES (UUID, DESCRIPTION, KIOSKID)
VALUES (SYS_GUID, 'DEFAULT 0 VAT', '');

INSERT INTO CATEGORIES (UUID, DESCRIPTION, KIOSKID)
VALUES (SYS_GUID, 'DEFAULT 3 VAT', '');

INSERT INTO CATEGORIES (UUID, DESCRIPTION, KIOSKID)
VALUES (SYS_GUID, 'DEFAULT 5 VAT', '');

INSERT INTO CATEGORIES (UUID, DESCRIPTION, KIOSKID)
VALUES (SYS_GUID, 'DEFAULT 19 VAT', '');

-- PAYMENTS
ALTER TABLE PAYMENTS
ADD (
    KIOSKID VARCHAR2(32),
    CONSTRAINT PAYMENTS_FK_KIOSKID
        FOREIGN KEY (KIOSKID)
        REFERENCES KIOSK (KIOSKID)
);
ALTER TABLE PAYMENTS
ADD UPDATED_AT TIMESTAMP DEFAULT CURRENT_TIMESTAMP;

-- RECEIPTS
ALTER TABLE RECEIPTS
ADD (
    KIOSKID VARCHAR2(32),
    CONSTRAINT RECEIPTS_FK_KIOSKID
        FOREIGN KEY (KIOSKID)
        REFERENCES KIOSK (KIOSKID)
);

UPDATE RECEIPTS SET KIOSKID = '55F3FEB197474ECAA84867CFB8CD8CC6' ;
ALTER TABLE RECEIPTS 
ADD UPDATED_AT TIMESTAMP DEFAULT CURRENT_TIMESTAMP;

-- BUTTONS, ADD KIOSKID
BEGIN

    FOR i IN 1..23 LOOP

        BEGIN
            EXECUTE IMMEDIATE
                'ALTER TABLE BTN_POS' || i ||
                ' ADD (KIOSKID VARCHAR2(32))';

            EXECUTE IMMEDIATE
                'ALTER TABLE BTN_POS' || i ||
                ' ADD CONSTRAINT BTN_POS' || i || '_FK_KIOSK
                   FOREIGN KEY (KIOSKID)
                   REFERENCES KIOSK(KIOSKID)';
        EXCEPTION
            WHEN OTHERS THEN
                IF SQLCODE <> -1430 THEN
                    RAISE;
                END IF;
        END;

        BEGIN
            EXECUTE IMMEDIATE
                'ALTER TABLE BTN_POS' || i || '_DET
                 ADD (KIOSKID VARCHAR2(32))';

            EXECUTE IMMEDIATE
                'ALTER TABLE BTN_POS' || i || '_DET
                 ADD CONSTRAINT BTN_POS' || i || '_DET_FK_KIOSK
                 FOREIGN KEY (KIOSKID)
                 REFERENCES KIOSK(KIOSKID)';
        EXCEPTION
            WHEN OTHERS THEN
                IF SQLCODE <> -1430 THEN
                    RAISE;
                END IF;
        END;

    END LOOP;

END;
/

-- ADD PRODUCT_UUID
BEGIN

    FOR i IN 1..23 LOOP

        ------------------------------------------------------------------
        -- Add PRODUCT_UUID column
        ------------------------------------------------------------------
        BEGIN
            EXECUTE IMMEDIATE
                'ALTER TABLE BTN_POS' || i || '_DET
                 ADD (PRODUCT_UUID VARCHAR2(32))';
        EXCEPTION
            WHEN OTHERS THEN
                IF SQLCODE <> -1430 THEN -- column already exists
                    RAISE;
                END IF;
        END;

        ------------------------------------------------------------------
        -- Populate PRODUCT_UUID
        ------------------------------------------------------------------
        EXECUTE IMMEDIATE
            'UPDATE BTN_POS' || i || '_DET d
               SET PRODUCT_UUID =
                   (
                       SELECT p.UUID
                         FROM PRODUCTS p
                        WHERE p.SERNO = d.PRODUCT_SERNO
                   )
             WHERE PRODUCT_SERNO IS NOT NULL';

        ------------------------------------------------------------------
        -- Create index
        ------------------------------------------------------------------
        BEGIN
            EXECUTE IMMEDIATE
                'CREATE INDEX IDX_BTN_POS' || i || '_DET_PRODUCT_UUID
                   ON BTN_POS' || i || '_DET(PRODUCT_UUID)';
        EXCEPTION
            WHEN OTHERS THEN
                IF SQLCODE <> -955 THEN -- index already exists
                    RAISE;
                END IF;
        END;

        ------------------------------------------------------------------
        -- Foreign key
        ------------------------------------------------------------------
        BEGIN
            EXECUTE IMMEDIATE
                'ALTER TABLE BTN_POS' || i || '_DET
                 ADD CONSTRAINT BTN_POS' || i || '_DET_FK_PRODUCT_UUID
                 FOREIGN KEY (PRODUCT_UUID)
                 REFERENCES PRODUCTS(UUID)';
        EXCEPTION
            WHEN OTHERS THEN
                IF SQLCODE <> -2261 THEN
                    RAISE;
                END IF;
        END;

    END LOOP;

    COMMIT;

END;
/

-- Populate kioskid
BEGIN

    FOR i IN 1..23 LOOP

        EXECUTE IMMEDIATE
            'UPDATE BTN_POS' || i || '
             SET KIOSKID = ''55F3FEB197474ECAA84867CFB8CD8CC6''
             WHERE KIOSKID IS NULL';

        EXECUTE IMMEDIATE
            'UPDATE BTN_POS' || i || '_DET
             SET KIOSKID = ''55F3FEB197474ECAA84867CFB8CD8CC6''
             WHERE KIOSKID IS NULL';

      COMMIT;
    END LOOP; 
END;
/

-- UPDATED_AT
BEGIN

    FOR i IN 1..23 LOOP

        ------------------------------------------------------------------
        -- BTN_POSx
        ------------------------------------------------------------------
        BEGIN
            EXECUTE IMMEDIATE
                'ALTER TABLE BTN_POS' || i ||
                ' ADD (UPDATED_AT TIMESTAMP(6) DEFAULT CURRENT_TIMESTAMP)';
        EXCEPTION
            WHEN OTHERS THEN
                IF SQLCODE <> -1430 THEN -- column already exists
                    RAISE;
                END IF;
        END;

        ------------------------------------------------------------------
        -- BTN_POSx_DET
        ------------------------------------------------------------------
        BEGIN
            EXECUTE IMMEDIATE
                'ALTER TABLE BTN_POS' || i || '_DET
                 ADD (UPDATED_AT TIMESTAMP(6) DEFAULT CURRENT_TIMESTAMP)';
        EXCEPTION
            WHEN OTHERS THEN
                IF SQLCODE <> -1430 THEN
                    RAISE;
                END IF;
        END;

    END LOOP;

END;
/

-- INVOICES
DECLARE

    v_count NUMBER;

BEGIN


    -------------------------------------------------------
    -- ADD UUID
    -------------------------------------------------------
    SELECT COUNT(*)
    INTO v_count
    FROM USER_TAB_COLUMNS
    WHERE TABLE_NAME = 'INVOICES'
    AND COLUMN_NAME = 'UUID';


    IF v_count = 0 THEN

        EXECUTE IMMEDIATE
        '
        ALTER TABLE INVOICES
        ADD UUID VARCHAR2(32)
        ';

    END IF;



    -------------------------------------------------------
    -- POPULATE UUID
    -------------------------------------------------------
    EXECUTE IMMEDIATE
    '
    UPDATE INVOICES
    SET UUID = RAWTOHEX(SYS_GUID())
    WHERE UUID IS NULL
    ';



    -------------------------------------------------------
    -- MAKE UUID NOT NULL
    -------------------------------------------------------
    EXECUTE IMMEDIATE
    '
    ALTER TABLE INVOICES
    MODIFY UUID NOT NULL
    ';



    -------------------------------------------------------
    -- ADD UNIQUE CONSTRAINT UUID
    -------------------------------------------------------
    SELECT COUNT(*)
    INTO v_count
    FROM USER_CONSTRAINTS
    WHERE TABLE_NAME = 'INVOICES'
    AND CONSTRAINT_NAME = 'UK_INVOICES_UUID';


    IF v_count = 0 THEN

        EXECUTE IMMEDIATE
        '
        ALTER TABLE INVOICES
        ADD CONSTRAINT UK_INVOICES_UUID
        UNIQUE(UUID)
        ';

    END IF;




    -------------------------------------------------------
    -- ADD KIOSKID
    -------------------------------------------------------
    SELECT COUNT(*)
    INTO v_count
    FROM USER_TAB_COLUMNS
    WHERE TABLE_NAME='INVOICES'
    AND COLUMN_NAME='KIOSKID';


    IF v_count = 0 THEN

        EXECUTE IMMEDIATE
        '
        ALTER TABLE INVOICES
        ADD KIOSKID VARCHAR2(32)
        ';

    END IF;



    -------------------------------------------------------
    -- POPULATE EXISTING KIOSKID
    -------------------------------------------------------
    EXECUTE IMMEDIATE
    '
    UPDATE INVOICES
    SET KIOSKID = ''55F3FEB197474ECAA84867CFB8CD8CC6''
    WHERE KIOSKID IS NULL
    ';



    -------------------------------------------------------
    -- ADD UPDATED_AT
    -------------------------------------------------------
    SELECT COUNT(*)
    INTO v_count
    FROM USER_TAB_COLUMNS
    WHERE TABLE_NAME='INVOICES'
    AND COLUMN_NAME='UPDATED_AT';


    IF v_count = 0 THEN

        EXECUTE IMMEDIATE
        '
        ALTER TABLE INVOICES
        ADD UPDATED_AT TIMESTAMP DEFAULT CURRENT_TIMESTAMP
        ';

    END IF;



    -------------------------------------------------------
    -- FK KIOSK
    -------------------------------------------------------
    SELECT COUNT(*)
    INTO v_count
    FROM USER_CONSTRAINTS
    WHERE TABLE_NAME='INVOICES'
    AND CONSTRAINT_NAME='INVOICES_FK_KIOSKID';


    IF v_count = 0 THEN

        EXECUTE IMMEDIATE
        '
        ALTER TABLE INVOICES
        ADD CONSTRAINT INVOICES_FK_KIOSKID
        FOREIGN KEY(KIOSKID)
        REFERENCES KIOSK(KIOSKID)
        ';

    END IF;



    COMMIT;


END;
/

-- INVOICES_DET
DECLARE

    v_count NUMBER;

BEGIN


    -------------------------------------------------------
    -- ADD UUID
    -------------------------------------------------------
    SELECT COUNT(*)
    INTO v_count
    FROM USER_TAB_COLUMNS
    WHERE TABLE_NAME='INVOICES_DET'
    AND COLUMN_NAME='UUID';


    IF v_count = 0 THEN

        EXECUTE IMMEDIATE
        '
        ALTER TABLE INVOICES_DET
        ADD UUID VARCHAR2(32)
        ';

    END IF;



    -------------------------------------------------------
    -- ADD INV_UUID
    -------------------------------------------------------
    SELECT COUNT(*)
    INTO v_count
    FROM USER_TAB_COLUMNS
    WHERE TABLE_NAME='INVOICES_DET'
    AND COLUMN_NAME='INV_UUID';


    IF v_count = 0 THEN

        EXECUTE IMMEDIATE
        '
        ALTER TABLE INVOICES_DET
        ADD INV_UUID VARCHAR2(32)
        ';

    END IF;



    -------------------------------------------------------
    -- ADD PRODUCT_UUID
    -------------------------------------------------------
    SELECT COUNT(*)
    INTO v_count
    FROM USER_TAB_COLUMNS
    WHERE TABLE_NAME='INVOICES_DET'
    AND COLUMN_NAME='PRODUCT_UUID';


    IF v_count = 0 THEN

        EXECUTE IMMEDIATE
        '
        ALTER TABLE INVOICES_DET
        ADD PRODUCT_UUID VARCHAR2(32)
        ';

    END IF;



    -------------------------------------------------------
    -- ADD KIOSKID
    -------------------------------------------------------
    SELECT COUNT(*)
    INTO v_count
    FROM USER_TAB_COLUMNS
    WHERE TABLE_NAME='INVOICES_DET'
    AND COLUMN_NAME='KIOSKID';


    IF v_count = 0 THEN

        EXECUTE IMMEDIATE
        '
        ALTER TABLE INVOICES_DET
        ADD KIOSKID VARCHAR2(32)
        ';

    END IF;



    -------------------------------------------------------
    -- ADD UPDATED_AT
    -------------------------------------------------------
    SELECT COUNT(*)
    INTO v_count
    FROM USER_TAB_COLUMNS
    WHERE TABLE_NAME='INVOICES_DET'
    AND COLUMN_NAME='UPDATED_AT';


    IF v_count = 0 THEN

        EXECUTE IMMEDIATE
        '
        ALTER TABLE INVOICES_DET
        ADD UPDATED_AT TIMESTAMP DEFAULT CURRENT_TIMESTAMP
        ';

    END IF;


    COMMIT;


END;
/


--------------------------------------------------------------------------------
-- Populate PRODUCT_UUID from PRODUCTS.SERNO START
--------------------------------------------------------------------------------

MERGE INTO INVOICES_DET d
USING
(
    SELECT SERNO,
           UUID
    FROM PRODUCTS
    WHERE UUID IS NOT NULL
) p
ON
(
    d.INV_PR_SERNO = p.SERNO
)
WHEN MATCHED THEN
UPDATE SET
    d.PRODUCT_UUID = p.UUID
WHERE d.PRODUCT_UUID IS NULL;

COMMIT;

--------------------------------------------------------------------------------
-- Populate PRODUCT_UUID from PRODUCTS.SERNO END
--------------------------------------------------------------------------------



UPDATE /*+ PARALLEL(4) */
INVOICES_DET
SET UUID = RAWTOHEX(SYS_GUID())
WHERE UUID IS NULL;

COMMIT;

MERGE /*+ PARALLEL(4) */
INTO INVOICES_DET d

USING
(
    SELECT
        SERNO,
        UUID,
        KIOSKID
    FROM INVOICES
) i

ON
(
    d.INV_SERNO = i.SERNO
)

WHEN MATCHED THEN UPDATE SET

    d.INV_UUID = i.UUID,
    d.KIOSKID = i.KIOSKID

WHERE d.INV_UUID IS NULL;

COMMIT;

MERGE /*+ PARALLEL(4) */
INTO INVOICES_DET d

USING
(
    SELECT
        SERNO,
        UUID
    FROM PRODUCTS
) p

ON
(
    d.INV_PR_SERNO = p.SERNO
)

WHEN MATCHED THEN UPDATE SET

    d.PRODUCT_UUID = p.UUID

WHERE d.PRODUCT_UUID IS NULL;

COMMIT;

CREATE INDEX IDX_INVDET_UUID
ON INVOICES_DET(UUID);


CREATE INDEX IDX_INVDET_INV_UUID
ON INVOICES_DET(INV_UUID);


CREATE INDEX IDX_INVDET_PRODUCT_UUID
ON INVOICES_DET(PRODUCT_UUID);


CREATE INDEX IDX_INVDET_SYNC
ON INVOICES_DET(KIOSKID, UPDATED_AT);

-------


--a. BARCODES
select count(*) from barcodes where product_uuid is null;

MERGE INTO barcodes b
USING (
    SELECT serno, uuid
    FROM products
) p
ON (b.product_serno = p.serno)
WHEN MATCHED THEN
    UPDATE SET b.product_uuid = p.uuid
    WHERE b.product_uuid IS NULL;
commit;

--BOXBARCODES
select * from BOXBARCODES WHERE product_uuid is null;

--INVOICES
select count(*) from invoices_det 
where uuid is null or
      inv_uuid is null or 
      product_uuid is null;

DECLARE
    v_rows NUMBER;
BEGIN
    LOOP
        UPDATE invoices_det
        SET uuid = SYS_GUID()
        WHERE ROWID IN (
            SELECT ROWID
            FROM invoices_det
            WHERE uuid IS NULL
            AND ROWNUM <= 5000
        );

        v_rows := SQL%ROWCOUNT;

        COMMIT;

        EXIT WHEN v_rows = 0;
    END LOOP;
END;
/

MERGE INTO invoices_det d
USING (
    SELECT
        d.ROWID rid,
        i.uuid AS inv_uuid,
        p.uuid AS product_uuid
    FROM invoices_det d
         LEFT JOIN invoices i
             ON i.serno = d.inv_serno
         LEFT JOIN products p
             ON p.serno = d.inv_pr_serno
    WHERE d.inv_uuid IS NULL
       OR d.product_uuid IS NULL
) s
ON (d.ROWID = s.rid)
WHEN MATCHED THEN
UPDATE SET
    d.inv_uuid     = CASE
                        WHEN d.inv_uuid IS NULL THEN s.inv_uuid
                        ELSE d.inv_uuid
                     END,
    d.product_uuid = CASE
                        WHEN d.product_uuid IS NULL THEN s.product_uuid
                        ELSE d.product_uuid
                     END;

--d. PRODUCTs
select * from products where uuid is null;

--e. RECEIPTS
select * from receipts where uuid is null;

--f. RECEiPTS_DET
select count(*) from receipts_det where RECEIPT_UUID is null;
DECLARE
    v_rows NUMBER;
BEGIN
    LOOP

        MERGE INTO receipts_det d
        USING (
            SELECT d.ROWID rid,
                   r.uuid receipt_uuid
            FROM receipts_det d
                 JOIN receipts r
                   ON r.serno = d.receipt_serno
            WHERE d.receipt_uuid IS NULL
              AND ROWNUM <= 1000
        ) s
        ON (d.ROWID = s.rid)
        WHEN MATCHED THEN
            UPDATE SET d.receipt_uuid = s.receipt_uuid;

        v_rows := SQL%ROWCOUNT;

        COMMIT;

        EXIT WHEN v_rows = 0;

    END LOOP;
END;
/

select count(*) from receipts_det where PRODUCT_UUID is null;
DECLARE
    v_rows NUMBER;
BEGIN
    LOOP

        MERGE INTO receipts_det d
        USING (
            SELECT d.ROWID rid,
                   p.uuid product_uuid
            FROM receipts_det d
                 JOIN products p
                   ON p.serno = d.product_serno
            WHERE d.product_uuid IS NULL
              AND ROWNUM <= 1000
        ) s
        ON (d.ROWID = s.rid)
        WHEN MATCHED THEN
            UPDATE SET d.product_uuid = s.product_uuid;

        v_rows := SQL%ROWCOUNT;

        COMMIT;

        EXIT WHEN v_rows = 0;

    END LOOP;
END;
/