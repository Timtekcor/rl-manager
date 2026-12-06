-- RL Manager · mode Cartes en ligne (étape 6) : chaque joueur publie son équipe,
-- qui sert d'adversaire aux autres joueurs de la même division (jouée par l'ordinateur).
-- À coller une fois dans Supabase › SQL Editor › New query, puis « Run ». Le script peut être relancé sans risque.
-- Les joueurs se connectent en anonyme (Authentication › Sign In / Providers › « Allow anonymous sign-ins »).

create table if not exists public.equipes (
  user_id    uuid primary key references auth.users(id) on delete cascade,
  pseudo     text not null check (char_length(pseudo) between 1 and 16),
  code       text not null check (char_length(code) < 2000 and code like 'RLMC1.%'),
  note       smallint not null check (note between 1 and 99),
  chimie     smallint not null default 0 check (chimie between 0 and 9),
  division   smallint not null default 10 check (division between 0 and 10),
  victoires  integer not null default 0 check (victoires >= 0),
  defaites   integer not null default 0 check (defaites >= 0),
  maj        timestamptz not null default now()
);

alter table public.equipes enable row level security;

-- Droits de base pour les joueurs connectés (les nouveaux projets Supabase ne les donnent plus automatiquement) ;
-- les règles RLS ci-dessous limitent ensuite chacun à sa propre ligne en écriture.
grant select, insert, update on public.equipes to authenticated;
revoke all on public.equipes from anon;

drop policy if exists "equipes lisibles" on public.equipes;
create policy "equipes lisibles" on public.equipes
  for select to authenticated using (true);

drop policy if exists "chacun publie son equipe" on public.equipes;
create policy "chacun publie son equipe" on public.equipes
  for insert to authenticated with check ((select auth.uid()) = user_id);

drop policy if exists "chacun modifie son equipe" on public.equipes;
create policy "chacun modifie son equipe" on public.equipes
  for update to authenticated using ((select auth.uid()) = user_id) with check ((select auth.uid()) = user_id);

create index if not exists equipes_division_maj on public.equipes (division, maj desc);

-- Un adversaire au hasard parmi les équipes publiées ces 30 derniers jours,
-- de la même division si possible, sinon d'une division voisine.
create or replace function public.adversaire(p_div integer)
returns setof public.equipes
language sql stable security invoker set search_path = public
as $$
  select * from public.equipes
  where user_id <> (select auth.uid())
    and abs(division - p_div) <= 1
    and maj > now() - interval '30 days'
  order by abs(division - p_div), random()
  limit 1;
$$;

revoke execute on function public.adversaire(integer) from anon, public;
grant execute on function public.adversaire(integer) to authenticated;

-- Étape 7 : classement en ligne (palier et points de la semaine publiés avec l'équipe).
alter table public.equipes add column if not exists palier smallint not null default 0;
alter table public.equipes add column if not exists pts_semaine smallint not null default 0;
alter table public.equipes add column if not exists semaine integer not null default 0;
create index if not exists equipes_classement on public.equipes (division, palier desc, victoires desc);
