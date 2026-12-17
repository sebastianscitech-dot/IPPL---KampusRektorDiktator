-- Riwayat pesanan dan hak Sandbox. Hanya server (service role) yang boleh menulis.
create table if not exists public.pesanan (
  order_id   text primary key,
  user_id    uuid not null references auth.users (id) on delete cascade,
  jumlah     integer not null,
  status     text not null default 'menunggu',
  dibuat     timestamptz not null default now()
);

create table if not exists public.hak (
  user_id    uuid primary key references auth.users (id) on delete cascade,
  sandbox    boolean not null default false,
  diperbarui timestamptz not null default now()
);

alter table public.pesanan enable row level security;
alter table public.hak enable row level security;

-- Pemain hanya boleh membaca haknya sendiri
drop policy if exists "baca hak sendiri" on public.hak;
create policy "baca hak sendiri" on public.hak
  for select to authenticated using (auth.uid() = user_id);

grant select on public.hak to authenticated;
grant all on public.hak, public.pesanan to service_role;
