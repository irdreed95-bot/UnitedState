-- Additive character profile storage. Existing player/account data is preserved.
BEGIN;
CREATE TABLE IF NOT EXISTS character_profiles (
  player_id uuid PRIMARY KEY REFERENCES players(id) ON DELETE CASCADE,
  character_id text NOT NULL CHECK (character_id IN (
    'male_01','male_02','male_03','male_04','male_05','male_06',
    'female_01','female_02','female_03','female_04','female_05','female_06'
  )),
  first_name text NOT NULL CHECK (char_length(first_name) BETWEEN 2 AND 24),
  last_name text NOT NULL CHECK (char_length(last_name) BETWEEN 2 AND 24),
  name_suffix text CHECK (name_suffix IS NULL OR char_length(name_suffix) BETWEEN 2 AND 5),
  created_at timestamptz NOT NULL DEFAULT now(),
  updated_at timestamptz NOT NULL DEFAULT now()
);
CREATE INDEX IF NOT EXISTS character_profiles_character_id_idx ON character_profiles(character_id);
COMMIT;
