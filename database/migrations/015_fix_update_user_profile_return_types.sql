CREATE OR REPLACE FUNCTION public.fn_update_user_profile(
    p_user_id UUID,
    p_full_name VARCHAR(150),
    p_user_name VARCHAR(100),
    p_normalized_user_name VARCHAR(100),
    p_city VARCHAR(100),
    p_date_of_birth DATE,
    p_bio VARCHAR(500),
    p_preferred_language VARCHAR(10),
    p_preferred_city VARCHAR(100)
)
RETURNS TABLE
(
    id UUID,
    full_name VARCHAR,
    user_name VARCHAR,
    email VARCHAR,
    phone_number VARCHAR,
    phone_verified_at TIMESTAMPTZ,
    profile_image_path VARCHAR,
    city VARCHAR,
    country_code VARCHAR,
    date_of_birth DATE,
    bio TEXT,
    preferred_language VARCHAR,
    preferred_city VARCHAR
)
LANGUAGE plpgsql
AS $$
BEGIN

UPDATE public.users AS u
SET
    full_name = p_full_name,
    user_name = p_user_name,
    normalized_user_name = p_normalized_user_name,
    city = p_city,
    updated_at = NOW()
WHERE u.id = p_user_id
  AND u.deleted_at IS NULL;

IF NOT FOUND THEN
        RETURN;
END IF;

INSERT INTO public.user_profiles
(
    user_id,
    date_of_birth,
    bio,
    preferred_language,
    preferred_city,
    created_at,
    updated_at
)
VALUES
    (
        p_user_id,
        p_date_of_birth,
        p_bio,
        p_preferred_language,
        p_preferred_city,
        NOW(),
        NOW()
    )
    ON CONFLICT (user_id)
    DO UPDATE SET
    date_of_birth = EXCLUDED.date_of_birth,
               bio = EXCLUDED.bio,
               preferred_language = EXCLUDED.preferred_language,
               preferred_city = EXCLUDED.preferred_city,
               updated_at = NOW();

RETURN QUERY
SELECT
    u.id,
    u.full_name,
    u.user_name,
    u.email,
    u.phone_number,
    u.phone_verified_at,
    u.profile_image_path,
    u.city,
    u.country_code::VARCHAR,
    up.date_of_birth,
    up.bio::TEXT,
    up.preferred_language,
    up.preferred_city
FROM public.users AS u
         LEFT JOIN public.user_profiles AS up
                   ON up.user_id = u.id
WHERE u.id = p_user_id;

END;
$$;
