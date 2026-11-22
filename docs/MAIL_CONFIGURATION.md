# Konfiguracja poczty SMTP

Ustawienia z `Prompty/Mail.txt` zostały odwzorowane w sekcji `Mail` oraz w obu plikach Compose:

- serwer: `ssl0.ovh.net`;
- port: `465`;
- szyfrowanie: SSL/TLS;
- użytkownik i adres nadawcy: `biuro@gbcom.pl`.

Hasło nie jest przechowywane w repozytorium. Należy ustawić je jako `MAIL_PASSWORD` w menedżerze sekretów lub pliku `.env` na danym środowisku. Wysyłka pozostaje domyślnie wyłączona (`MAIL_ENABLED=false`) do czasu potwierdzenia dostawcy SMTP i zakresu przetwarzania danych w rejestrze dostawców.

Przykład konfiguracji środowiskowej:

```dotenv
MAIL_ENABLED=true
MAIL_HOST=ssl0.ovh.net
MAIL_PORT=465
MAIL_USE_SSL=true
MAIL_USERNAME=biuro@gbcom.pl
MAIL_PASSWORD=<sekret-poza-repozytorium>
MAIL_FROM_ADDRESS=biuro@gbcom.pl
MAIL_FROM_NAME=GASTRO-SPOT
```

Sekret z promptu jest zredagowany i nie może być użyty jako hasło produkcyjne. Przed aktywacją należy wygenerować nowe hasło, przechowywać je poza repozytorium i wykonać test wysyłki na skrzynkę kontrolną.
