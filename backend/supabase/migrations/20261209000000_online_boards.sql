-- Gabalio's Den: online leaderboards.
--
-- The public (anon) key can only call two functions: public.submit_score and
-- public.board_top. Every table lives in the "private" schema, which the API
-- does not expose, has row level security on and no policies, and is revoked
-- from anon and authenticated. The functions are SECURITY DEFINER with an
-- empty search_path, so every name in them is schema-qualified.
--
-- What is stored per row: a SHA-256 hash of the device's random id (never the
-- id itself), the board, the period, the class, the house name and the run's
-- score, floor, Blight and whether it escaped. No IP address, no account, no
-- e-mail, nothing personal. See docs/LEADERBOARDS.md for the rules and the
-- reasoning behind each bound.

create schema if not exists private;
revoke all on schema private from public, anon, authenticated;

-- ---------------------------------------------------------------- tables

create table private.entries (
  device_hash text    not null check (device_hash ~ '^[0-9a-f]{64}$'),
  board       text    not null check (board in ('daily', 'class_day', 'class_all', 'week', 'season')),
  hero_class  text    not null default '' check (hero_class in ('', 'Knight', 'Duelist', 'Brute', 'Alchemist', 'Bard')),
  period      int     not null check (period >= 0),
  house       text    not null check (char_length(house) between 8 and 22),
  score       bigint  not null check (score >= 0),
  floor       int     not null check (floor between 1 and 99),
  blight      int     not null check (blight between 0 and 50),
  escaped     boolean not null,
  updated_at  timestamptz not null default now(),
  primary key (device_hash, board, hero_class, period)
);

create index entries_rank on private.entries (board, hero_class, period, score desc, escaped desc, floor desc, updated_at);

-- Every attempt, for the rate limit only: the hash and the time. Pruned after a day.
create table private.submit_log (
  device_hash text        not null,
  at          timestamptz not null default now()
);

create index submit_log_device on private.submit_log (device_hash, at);

-- Words a house name may not contain (lower case, plain letters).
create table private.blocked_words (
  word text primary key check (word ~ '^[a-z]{3,}$')
);

alter table private.entries       enable row level security;
alter table private.submit_log    enable row level security;
alter table private.blocked_words enable row level security;
revoke all on all tables in schema private from public, anon, authenticated;
revoke all on all sequences in schema private from public, anon, authenticated;

insert into private.blocked_words (word) values
  ('fuck'), ('fuk'), ('shit'), ('cunt'), ('cock'), ('dick'), ('penis'), ('vagina'), ('pussy'),
  ('whore'), ('slut'), ('bitch'), ('bastard'), ('wank'), ('twat'), ('porn'), ('rape'), ('rapist'),
  ('nazi'), ('hitler'), ('kkk'), ('nigger'), ('nigga'), ('negro'), ('faggot'), ('fag'), ('dyke'),
  ('tranny'), ('retard'), ('spastic'), ('chink'), ('gook'), ('kike'), ('spic'), ('wetback'), ('paki'),
  ('coon'), ('jihad'), ('isis'), ('pedo'), ('paedo'), ('incest'), ('cum'), ('anal'), ('anus'),
  ('sik'), ('siktir'), ('amk'), ('orospu'), ('pic'), ('yarrak'), ('yarak'), ('got'), ('ibne'), ('kahpe'),
  ('pezevenk'), ('gavat'), ('puta'), ('puto'), ('mierda'), ('cabron'), ('maricon'), ('scheisse'),
  ('hure'), ('fotze'), ('wichser'), ('putain'), ('merde'), ('salope'), ('connard'), ('enculer'),
  ('cazzo'), ('stronzo'), ('troia'), ('kurwa'), ('pizda'), ('chuj'), ('blyat'), ('suka')
on conflict do nothing;

-- ---------------------------------------------------------------- helpers (not exposed)

-- The live day: UTC days since Monday 5 January 2026 (LiveCalendar.Epoch).
create or replace function private.live_day() returns int
language sql stable set search_path = '' as
$$ select floor(extract(epoch from (now() - timestamptz '2026-01-05 00:00:00+00')) / 86400)::int $$;

-- Which periods a board accepts now: the current one and the one of the
-- previous day (a run that ended just after midnight UTC, or a submit that
-- waited in the device's retry queue).
create or replace function private.period_ok(p_board text, p_period int) returns boolean
language sql stable set search_path = '' as
$$
  select case p_board
    when 'daily'     then p_period in (private.live_day(), private.live_day() - 1)
    when 'class_day' then p_period in (private.live_day(), private.live_day() - 1)
    when 'week'      then p_period in (private.live_day() / 7, (private.live_day() - 1) / 7)
    when 'season'    then p_period in (private.live_day() / 28, (private.live_day() - 1) / 28)
    when 'class_all' then p_period = 0
    else false
  end
$$;

-- The most a run that ended on floor p_floor can score (see docs/LEADERBOARDS.md,
-- "Score bounds"). Gold: at most 3500 x floor a floor, times 1.3 for each
-- Whispering Idol the run could have met (one per nine floors, plus one).
create or replace function private.max_gold(p_floor int) returns numeric
language sql immutable set search_path = '' as
$$
  select 3500::numeric * power(1.3::numeric, (p_floor / 9) + 1) * p_floor * (p_floor + 1) / 2
$$;

create or replace function private.max_score(p_board text, p_floor int, p_blight int) returns numeric
language sql immutable set search_path = '' as
$$
  select case
    when p_board = 'daily' then private.max_gold(p_floor)
    else (100::numeric * p_floor
          + 300 * (least(5, p_floor / 3) + case when p_floor >= 18 then 1 else 0 end)
          + private.max_gold(p_floor) / 2)
         * (1 + 0.1 * p_blight)
         * case when p_board = 'week' then 1.15 else 1 end
         + 1
  end
$$;

create or replace function private.letters() returns text
language sql immutable set search_path = '' as
$$
  select 'A-Za-zÀÁÂÃÄÅÆÇÈÉÊËÌÍÎÏÐÑÒÓÔÕÖØÙÚÛÜÝÞßàáâãäåæçèéêëìíîïðñòóôõöøùúûüýþÿ'
      || 'ĀāĂăĄąĆćČčĎďĐđĒēĖėĘęĚěĞğĢģĪīĮįİıĶķĹĺĻļĽľŁłŃńŅņŇňŌōŐőŒœŔŕŖŗŘřŚśŞşŠšŢţŤťŪūŮůŰűŲųŴŵŶŷŸŹźŻżŽž'
      || 'ȘșȚțẀẁẂẃẄẅỲỳ'
$$;

-- A house name as the game writes it: "House " and 2 to 16 letters, with
-- single spaces, hyphens or apostrophes between them (HouseName.Clean). The
-- letters are A to Z and the accented letters every game font draws
-- (NameLetters.Drawn).
create or replace function private.house_ok(p_house text) returns boolean
language sql immutable set search_path = '' as
$$
  select p_house is not null
     and char_length(p_house) between 8 and 22
     and p_house ~ ('^House [' || private.letters() || ']+([ ''-][' || private.letters() || ']+)*$')
$$;

-- True when the name holds a blocked word: as a whole word, or, for words of
-- four letters or more, anywhere in the name with the gaps taken out.
create or replace function private.house_blocked(p_house text) returns boolean
language sql stable set search_path = '' as
$$
  with name as (
    select lower(translate(substr(p_house, 7),
      'ÀÁÂÃÄÅÇÈÉÊËÌÍÎÏÑÒÓÔÕÖØÙÚÛÜÝàáâãäåçèéêëìíîïñòóôõöøùúûüýÿĞğİıŞşÇçŠšŽžŁłŃńŚśŹźŻż',
      'AAAAAACEEEEIIIINOOOOOOUUUUYaaaaaaceeeeiiiinoooooouuuuyyGgIiSsCcSsZzLlNnSsZzZz')) as plain
  )
  select exists (
    select 1
    from private.blocked_words w, name
    where w.word = any (regexp_split_to_array(name.plain, '[ ''-]+'))
       or (char_length(w.word) >= 4 and position(w.word in regexp_replace(name.plain, '[ ''-]+', '', 'g')) > 0)
  )
$$;

revoke all on all functions in schema private from public, anon, authenticated;

-- ---------------------------------------------------------------- the API

-- submit_score: the only way onto a board. Answers
-- {accepted, reason, new_best, rank, total, server_day}; reason is one of
-- device, board, period, house, bounds, rate (accepted = false) or renamed
-- (accepted, but the name held a blocked word and is shown as "House Nameless").
create or replace function public.submit_score(
  p_device  text,
  p_board   text,
  p_class   text,
  p_period  int,
  p_house   text,
  p_score   bigint,
  p_floor   int,
  p_blight  int,
  p_escaped boolean
) returns jsonb
language plpgsql volatile security definer set search_path = '' as
$$
declare
  v_hash   text;
  v_class  text := coalesce(p_class, '');
  v_house  text := p_house;
  v_reason text := null;
  v_recent int;
  v_best   boolean := false;
  v_rank   int := 0;
  v_total  int := 0;
  v_day    int := private.live_day();
begin
  -- Who: a random v4 GUID made on the device. Only its hash is kept.
  if p_device is null or p_device !~ '^[0-9a-f]{8}-[0-9a-f]{4}-4[0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$' then
    return jsonb_build_object('accepted', false, 'reason', 'device', 'server_day', v_day);
  end if;
  v_hash := encode(sha256(convert_to(p_device, 'UTF8')), 'hex');

  -- Rate: at most 30 attempts in 10 minutes and 200 in a day per device.
  delete from private.submit_log where at < now() - interval '1 day';
  select count(*) into v_recent from private.submit_log where device_hash = v_hash and at > now() - interval '10 minutes';
  if v_recent >= 30 or (select count(*) from private.submit_log where device_hash = v_hash) >= 200 then
    return jsonb_build_object('accepted', false, 'reason', 'rate', 'server_day', v_day);
  end if;
  insert into private.submit_log (device_hash) values (v_hash);

  -- Which board: the whitelist, and the class only where the board has one.
  if p_board is null or p_board not in ('daily', 'class_day', 'class_all', 'week', 'season')
     or (p_board in ('class_day', 'class_all')) <> (v_class in ('Knight', 'Duelist', 'Brute', 'Alchemist', 'Bard'))
     or (p_board not in ('class_day', 'class_all') and v_class <> '') then
    return jsonb_build_object('accepted', false, 'reason', 'board', 'server_day', v_day);
  end if;

  -- When: the server's UTC day decides, never the device's clock.
  if p_period is null or not private.period_ok(p_board, p_period) then
    return jsonb_build_object('accepted', false, 'reason', 'period', 'server_day', v_day);
  end if;

  -- The house name: the game's shape and letters; a blocked word is not shown.
  if not private.house_ok(v_house) then
    return jsonb_build_object('accepted', false, 'reason', 'house', 'server_day', v_day);
  end if;
  if private.house_blocked(v_house) then
    v_house := 'House Nameless';
    v_reason := 'renamed';
  end if;

  -- Plausible: what the rules can produce on that floor.
  if p_score is null or p_floor is null or p_blight is null or p_escaped is null
     or p_score < 0 or p_floor < 1 or p_floor > 99 or p_blight < 0 or p_blight > 50
     or (p_board = 'daily' and p_blight <> 0)
     or (p_board = 'daily' and not p_escaped and p_score <> 0)
     or p_score > private.max_score(p_board, p_floor, p_blight) then
    return jsonb_build_object('accepted', false, 'reason', 'bounds', 'server_day', v_day);
  end if;

  -- One best row per device, board and period. The name follows the latest submit.
  insert into private.entries as e (device_hash, board, hero_class, period, house, score, floor, blight, escaped)
  values (v_hash, p_board, v_class, p_period, v_house, p_score, p_floor, p_blight, p_escaped)
  on conflict (device_hash, board, hero_class, period) do update
    set house = excluded.house,
        score = case when (excluded.score, excluded.escaped, excluded.floor) > (e.score, e.escaped, e.floor) then excluded.score else e.score end,
        floor = case when (excluded.score, excluded.escaped, excluded.floor) > (e.score, e.escaped, e.floor) then excluded.floor else e.floor end,
        blight = case when (excluded.score, excluded.escaped, excluded.floor) > (e.score, e.escaped, e.floor) then excluded.blight else e.blight end,
        escaped = case when (excluded.score, excluded.escaped, excluded.floor) > (e.score, e.escaped, e.floor) then excluded.escaped else e.escaped end,
        updated_at = case when (excluded.score, excluded.escaped, excluded.floor) > (e.score, e.escaped, e.floor) then now() else e.updated_at end
  returning (xmax = 0 or e.updated_at = now()) into v_best;

  select r.rank, r.total into v_rank, v_total
  from (
    select x.device_hash,
           row_number() over (order by x.score desc, x.escaped desc, x.floor desc, x.updated_at) as rank,
           count(*) over () as total
    from private.entries x
    where x.board = p_board and x.hero_class = v_class and x.period = p_period
  ) r
  where r.device_hash = v_hash;

  -- Day boards older than a week are dropped now and then.
  if random() < 0.02 then
    delete from private.entries
    where (board in ('daily', 'class_day') and period < v_day - 7)
       or (board = 'week' and period < v_day / 7 - 2)
       or (board = 'season' and period < v_day / 28 - 2);
  end if;

  return jsonb_build_object('accepted', true, 'reason', v_reason, 'new_best', coalesce(v_best, false),
                            'rank', v_rank, 'total', v_total, 'server_day', v_day);
end;
$$;

-- board_top: the best p_limit rows of a board (at most 50), ranked. When the
-- caller's own row is below them it is added at the end, with its real rank.
-- p_device is the caller's own id, only used to mark "mine"; it may be null.
create or replace function public.board_top(
  p_board  text,
  p_class  text,
  p_period int,
  p_limit  int,
  p_device text default null
) returns table (rank int, house text, score bigint, floor int, blight int, escaped boolean, is_mine boolean, total int, server_day int)
language sql stable security definer set search_path = '' as
$$
  with me as (
    select case when p_device ~ '^[0-9a-f]{8}-[0-9a-f]{4}-4[0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$'
                then encode(sha256(convert_to(p_device, 'UTF8')), 'hex') end as hash
  ),
  ranked as (
    select (row_number() over (order by e.score desc, e.escaped desc, e.floor desc, e.updated_at))::int as rank,
           e.house, e.score, e.floor, e.blight, e.escaped,
           (e.device_hash = (select hash from me)) as is_mine,
           (count(*) over ())::int as total
    from private.entries e
    where e.board = p_board and e.hero_class = coalesce(p_class, '') and e.period = p_period
  )
  select r.rank, r.house, r.score, r.floor, r.blight, r.escaped, coalesce(r.is_mine, false), r.total, private.live_day()
  from ranked r
  where r.rank <= least(greatest(coalesce(p_limit, 10), 1), 50) or r.is_mine
  order by r.rank
$$;

revoke all on function public.submit_score(text, text, text, int, text, bigint, int, int, boolean) from public;
revoke all on function public.board_top(text, text, int, int, text) from public;
grant execute on function public.submit_score(text, text, text, int, text, bigint, int, int, boolean) to anon, authenticated;
grant execute on function public.board_top(text, text, int, int, text) to anon, authenticated;
