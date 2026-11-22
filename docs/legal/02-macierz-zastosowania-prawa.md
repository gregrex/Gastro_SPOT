# Macierz zastosowania prawa

| Obszar | Status | Uzasadnienie / wymagane działanie |
|---|---|---|
| RODO | `DOTYCZY` | Konta, sesje i dane operacyjne; zatwierdzić role administratora/procesora, cele, retencję i dostawców. |
| Cookies i technologie podobne | `DOTYCZY` | Cookies sesji, Blazor i anty-CSRF są niezbędne; brak skryptów niekoniecznych. |
| CMP/TCF | `NIE DOTYCZY` | Brak reklam, analityki i innych niekoniecznych SDK; ponowna ocena przed ich dodaniem. |
| Marketing elektroniczny | `NIE DOTYCZY` | Brak newslettera i aktywnej komunikacji marketingowej. |
| Usługi drogą elektroniczną | `WARUNKOWO` | B2B panel operacyjny; regulamin wymaga zatwierdzenia modelu umowy i tenantów. |
| Prawa konsumenta / treści cyfrowe | `NIE DOTYCZY` | Brak sprzedaży i dostępu konsumenckiego w obecnym modelu; decyzję potwierdzić przed zmianą modelu. |
| Subskrypcje / płatności / odnowienia | `NIE DOTYCZY` | Brak planów, entitlementów i checkoutu. |
| Omnibus | `NIE DOTYCZY` | Brak cen/promocji dla konsumentów. |
| DSA | `NIE DOTYCZY` | Brak hostingu publicznych treści, platformy lub usług pośrednich. |
| AI Act | `NIE DOTYCZY` | Brak funkcji AI w tym repozytorium. |
| Polski Akt o Dostępności | `WARUNKOWO` | Zależny od modelu usługi i statusu przedsiębiorcy; wymagane potwierdzenie przed publikacją konsumencką. |
| Prawa autorskie | `DOTYCZY` | Wymagane źródła/licencje dla kodu, grafik, fontów i treści prawnych. |
| Małoletni | `NIE DOTYCZY` | Usługa B2B; `AllowsMinors=false`. |
| Dane szczególnych kategorii / biometria | `NIE DOTYCZY` | Brak funkcji wymagających takich danych; regulamin zabrania ich niepotrzebnego wprowadzania. |
| Profilowanie / decyzje automatyczne | `NIE DOTYCZY` | Brak profilowania marketingowego i decyzji automatycznych. |
| Transfer poza EOG | `WARUNKOWO` | Wymaga rejestru dostawców i aktualnej lokalizacji infrastruktury. |
| Hosting treści użytkownika | `NIE DOTYCZY` | Dane operacyjne organizacji nie są publicznym UGC; ponowna ocena przy dodaniu komentarzy/plików. |

Każdy status `WARUNKOWO` lub `WYMAGA_DECYZJI_PRAWNEJ` jest blokadą formalnej publikacji dokumentów, dopóki właściciel usługi nie zatwierdzi założeń.
