CREATE OR REPLACE FUNCTION public.fn_update_user_phone_number(
    p_user_id UUID,
    p_phone_number VARCHAR(20)
)
RETURNS TABLE
(
    "UserFound" BOOLEAN,
    "PhoneNumberUpdated" BOOLEAN
)
LANGUAGE plpgsql
AS $$
DECLARE
v_constraint_name TEXT;
BEGIN
UPDATE public.users
SET
    phone_number = p_phone_number,
    phone_verified_at = NOW(),
    updated_at = NOW()
WHERE id = p_user_id
  AND deleted_at IS NULL;

IF NOT FOUND THEN
        RETURN QUERY SELECT FALSE, FALSE;
RETURN;
END IF;

RETURN QUERY SELECT TRUE, TRUE;

EXCEPTION
    WHEN unique_violation THEN
        GET STACKED DIAGNOSTICS
            v_constraint_name = CONSTRAINT_NAME;

        IF v_constraint_name = 'uq_users_phone_number' THEN
            RETURN QUERY SELECT TRUE, FALSE;
ELSE
            RAISE;
END IF;
END;
$$;