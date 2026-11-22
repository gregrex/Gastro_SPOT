# Weryfikacja danych rejestrowych — 2026-08-24

## Wynik wstępny

Dane przekazane dla operatora w repozytorium i w `Prompty/prawo.txt` są zgodne z publicznym wpisem dotyczącym:

- `"GBCOM" Spółka z ograniczoną odpowiedzialnością`;
- KRS `0000238955`;
- NIP `7792261894`;
- REGON `300069407`;
- adresu `ul. Pogorzelska 2/8, 60-162 Poznań`;
- kapitału zakładowego `50 000 zł`.

Źródło kontrolne użyte podczas audytu: [publiczny wpis KRS w Internetowym Monitorze Sądowym i Gospodarczym](https://www.imsig.pl/krs/0000238955?strona=1).

## Ograniczenie

Jest to kontrola wstępna na podstawie publicznego źródła wtórnego, a nie aktualny urzędowy odpis KRS. Nie stanowi zgody na publikację dokumentów prawnych ani na przyjęcie roli GBCOM w modelu przetwarzania danych.

Przed wdrożeniem produkcyjnym administrator musi:

1. pobrać aktualny urzędowy odpis z Portalu Rejestrów Sądowych;
2. potwierdzić zgodność nazwy, adresu, reprezentacji i kapitału;
3. zatwierdzić, czy GBCOM jest operatorem/usługodawcą, administratorem, procesorem czy działa w modelu mieszanym;
4. zatwierdzić kontakty obsługi i reklamacji.

Do czasu tych decyzji `LegalComplianceSettings` oraz dokumenty prawne pozostają bramką przed publikacją produkcyjną.
