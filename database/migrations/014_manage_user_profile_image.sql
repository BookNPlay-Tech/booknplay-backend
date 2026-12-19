CREATE OR REPLACE FUNCTION public.fn_update_user_profile_image(
    p_user_id UUID,
    p_image_url VARCHAR(1000),
    p_public_id VARCHAR(500)
)
RETURNS TABLE
(
    "UserFound" BOOLEAN,
    "OldPublicId" VARCHAR(500)
)
LANGUAGE plpgsql
AS $$
DECLARE
v_old_public_id VARCHAR(500);
BEGIN
SELECT u.profile_image_public_id
INTO v_old_public_id
FROM public.users u
WHERE u.id = p_user_id
  AND u.deleted_at IS NULL
    FOR UPDATE;

IF NOT FOUND THEN
        RETURN QUERY SELECT FALSE, NULL::VARCHAR(500);
RETURN;
END IF;

UPDATE public.users
SET
    profile_image_path = p_image_url,
    profile_image_public_id = p_public_id,
    updated_at = NOW()
WHERE id = p_user_id;

RETURN QUERY SELECT TRUE, v_old_public_id;
END;
$$;

-- ==========================================================================
CREATE OR REPLACE FUNCTION public.fn_delete_user_profile_image(
    p_user_id UUID
)
RETURNS TABLE
(
    "UserFound" BOOLEAN,
    "OldImageUrl" VARCHAR(1000),
    "OldPublicId" VARCHAR(500)
)
LANGUAGE plpgsql
AS $$
DECLARE
v_old_image_url VARCHAR(1000);
    v_old_public_id VARCHAR(500);
BEGIN
SELECT u.profile_image_path, u.profile_image_public_id
INTO v_old_image_url, v_old_public_id
FROM public.users u
WHERE u.id = p_user_id
  AND u.deleted_at IS NULL
    FOR UPDATE;

IF NOT FOUND THEN
        RETURN QUERY
SELECT FALSE, NULL::VARCHAR(1000), NULL::VARCHAR(500);
RETURN;
END IF;

UPDATE public.users
SET
    profile_image_path = NULL,
    profile_image_public_id = NULL,
    updated_at = NOW()
WHERE id = p_user_id;

RETURN QUERY SELECT TRUE, v_old_image_url, v_old_public_id;
END;
$$;
