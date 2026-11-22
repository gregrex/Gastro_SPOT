# Architektura płatności — decyzja odroczona

Brak aktywnego systemu płatności. Przyszły system musi traktować backend jako źródło prawdy, rozdzielać produkt od entitlementu i nie ufać statusowi pochodzącemu wyłącznie z klienta.

Minimalny zakres przyszły: katalog produktów, weryfikacja zakupu po stronie serwera, idempotencja tokenów, stany pending/active/expired/revoked, synchronizacja Mobile–Web, audit log i kill switch.
