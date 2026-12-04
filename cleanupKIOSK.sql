select * from kiosk;

/*
55F3FEB197474ECAA84867CFB8CD8CC6
60B2683BA9EF9842E063020012ACB542
*/

delete from products where kioskid in ( '60B2683BA9EF9842E063020012ACB542' , '55F3FEB197474ECAA84867CFB8CD8CC6');
delete from users where kioskid in ( '60B2683BA9EF9842E063020012ACB542' , '55F3FEB197474ECAA84867CFB8CD8CC6');
delete from RECEIPTS_DET where kioskid in ( '60B2683BA9EF9842E063020012ACB542' , '55F3FEB197474ECAA84867CFB8CD8CC6');
delete from RECEIPTS where kioskid in ( '60B2683BA9EF9842E063020012ACB542' , '55F3FEB197474ECAA84867CFB8CD8CC6');
delete from PAYMENTS where kioskid in ( '60B2683BA9EF9842E063020012ACB542' , '55F3FEB197474ECAA84867CFB8CD8CC6');
delete from BARCODES where kioskid in ( '60B2683BA9EF9842E063020012ACB542' , '55F3FEB197474ECAA84867CFB8CD8CC6');
delete from BOXBARCODES where kioskid in ( '60B2683BA9EF9842E063020012ACB542' , '55F3FEB197474ECAA84867CFB8CD8CC6');
delete from LOTTERY where kioskid in ( '60B2683BA9EF9842E063020012ACB542' , '55F3FEB197474ECAA84867CFB8CD8CC6');
delete from categories where kioskid in ( '60B2683BA9EF9842E063020012ACB542' , '55F3FEB197474ECAA84867CFB8CD8CC6');
delete from global_params where kioskid in ( '60B2683BA9EF9842E063020012ACB542' , '55F3FEB197474ECAA84867CFB8CD8CC6');
delete from suppliers where kioskid in ( '60B2683BA9EF9842E063020012ACB542' , '55F3FEB197474ECAA84867CFB8CD8CC6');
delete from vat_types where kioskid in ( '60B2683BA9EF9842E063020012ACB542' , '55F3FEB197474ECAA84867CFB8CD8CC6');

SET SERVEROUTPUT ON;

DECLARE
    v_kioskid VARCHAR2(32) := 'YOUR_KIOSKID_HERE';
    v_deleted NUMBER := 0;
    v_total_deleted NUMBER := 0;
BEGIN

    FOR i IN 1..23 LOOP

        EXECUTE IMMEDIATE
            'DELETE FROM BTN_POS' || i ||
            ' WHERE KIOSKID = :1'
        USING v_kioskid;

        v_deleted := SQL%ROWCOUNT;
        v_total_deleted := v_total_deleted + v_deleted;

        DBMS_OUTPUT.PUT_LINE(
            'BTN_POS' || i || ': Deleted ' || v_deleted || ' records.'
        );

    END LOOP;

    COMMIT;

    DBMS_OUTPUT.PUT_LINE('--------------------------------');
    DBMS_OUTPUT.PUT_LINE(
        'TOTAL DELETED: ' || v_total_deleted
    );
    DBMS_OUTPUT.PUT_LINE('Deletion completed successfully.');

EXCEPTION
    WHEN OTHERS THEN
        ROLLBACK;
        DBMS_OUTPUT.PUT_LINE('ERROR: ' || SQLERRM);
        RAISE;
END;
/

SET SERVEROUTPUT ON;

DECLARE
    v_kioskid VARCHAR2(32) := 'YOUR_KIOSKID_HERE';
    v_deleted NUMBER := 0;
    v_total_deleted NUMBER := 0;
BEGIN
    IF v_kioskid IS NULL OR TRIM(v_kioskid) IS NULL THEN
        RAISE_APPLICATION_ERROR(-20001, 'KIOSKID cannot be empty.');
    END IF;

    DBMS_OUTPUT.PUT_LINE('======================================');
    DBMS_OUTPUT.PUT_LINE('BTN_POS DET CLEANUP');
    DBMS_OUTPUT.PUT_LINE('KIOSKID: ' || v_kioskid);
    DBMS_OUTPUT.PUT_LINE('======================================');

    FOR i IN 1..23 LOOP

        EXECUTE IMMEDIATE
            'DELETE FROM BTN_POS' || i || '_DET WHERE KIOSKID = :1'
        USING v_kioskid;

        v_deleted := SQL%ROWCOUNT;
        v_total_deleted := v_total_deleted + v_deleted;

        DBMS_OUTPUT.PUT_LINE(
            'BTN_POS' || i || '_DET: ' || v_deleted || ' rows deleted.'
        );

    END LOOP;

    COMMIT;

    DBMS_OUTPUT.PUT_LINE('--------------------------------------');
    DBMS_OUTPUT.PUT_LINE('TOTAL DELETED: ' || v_total_deleted);
    DBMS_OUTPUT.PUT_LINE('COMPLETED SUCCESSFULLY.');
    DBMS_OUTPUT.PUT_LINE('======================================');

EXCEPTION
    WHEN OTHERS THEN
        ROLLBACK;
        DBMS_OUTPUT.PUT_LINE('ERROR: ' || SQLERRM);
        DBMS_OUTPUT.PUT_LINE('ALL DELETIONS ROLLED BACK.');
        RAISE;
END;
/

/*

RECEIPTS_DET




*/