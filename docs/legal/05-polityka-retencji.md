# Polityka retencji

W aplikacji działa `PrivacyRetentionHostedService`. Po włączeniu `DataRetention:AutomatedCleanupEnabled` usuwa zakończone żądania prywatności po skonfigurowanym okresie (`CompletedPrivacyRequestDays`, domyślnie 1095 dni) oraz wygasłe zapisy akceptacji dokumentów po `ConsentRecordDays`. Usunięcie konta wcześniej anonimizuje powiązane żądania.

Automatyczne czyszczenie danych operacyjnych, logów, backupów i danych księgowych jest celowo wyłączone do czasu zatwierdzenia okresów przez administratora danych; nie wolno włączać go samą zmianą dokumentacji.

Status: roboczy; okresy wymagają decyzji biznesowej i prawnej.

- konto: przez czas istnienia konta, następnie usunięcie lub anonimizacja;
- zamówienia: zgodnie z obowiązkami rachunkowymi i przedawnieniem roszczeń;
- logi bezpieczeństwa: minimalny okres potrzebny do ochrony usługi;
- kopie zapasowe: rotacja zgodna z `backup.sh`, z kontrolą dostępu.

Weryfikacja: kwartalny przegląd tabel, logów i backupów oraz test realizacji żądania usunięcia.
