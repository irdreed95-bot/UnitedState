-- Additive character storage. Existing player/account rows are preserved.
CREATE TABLE IF NOT EXISTS player_characters (
  id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
  player_id uuid NOT NULL UNIQUE REFERENCES players(id) ON DELETE CASCADE,
  display_name varchar(24) NOT NULL CHECK (char_length(display_name) BETWEEN 3 AND 24),
  gender text NOT NULL CHECK (gender IN ('male','female')),
  model_key text NOT NULL CHECK (
    model_key IN (
      'male_01','male_02','male_03','male_04','male_05','male_06','male_07',
      'female_01','female_02','female_03','female_04','female_05','female_06'
    )
  ),
  clothing jsonb NOT NULL DEFAULT '{"top":"default","bottom":"default","shoes":"default","accessory":"none"}'::jsonb,
  created_at timestamptz NOT NULL DEFAULT now(),
  updated_at timestamptz NOT NULL DEFAULT now()
);
CREATE INDEX IF NOT EXISTS player_characters_player_idx ON player_characters(player_id);
