CREATE OR REPLACE FUNCTION public.fn_get_user_profile_by_id(p_user_id UUID)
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
LANGUAGE SQL
STABLE
AS $$
SELECT
    u.id,
    u.full_name,
    u.user_name,
    u.email,
    u.phone_number,
    u.phone_verified_at,
    u.profile_image_path,
    u.city,
    u.country_code,
    up.date_of_birth,
    up.bio,
    up.preferred_language,
    up.preferred_city
FROM public.users AS u
         LEFT JOIN public.user_profiles AS up
                   ON up.user_id = u.id
WHERE u.id = p_user_id
  AND u.deleted_at IS NULL;
$$;
