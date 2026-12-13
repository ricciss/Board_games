# 🎲 Board Games – Cirks un Don't Get Angry

Divas galda spēles, kas veidotas ar **Unity 6**. Galvenajā izvēlnē var izvēlēties, kuru spēli spēlēt:

- 🎪 **Cirks**: spēlētāji met kauliņu un pārvietojas pa 40 laukumiem ap cirka arēnu. Uzvar tas, kurš pirmais sasniedz **FINISH**.
- 🍭 **Don't Get Angry** (Riču raču): klasiskā "riču raču" saldumu karalistes stilā. Katram spēlētājam 4 figūras, kuras jāieved finišā, izsitot pretiniekus.

<!-- Šeit ieliec ekrānuzņēmumu ar galveno izvēlni -->
<img width="1575" height="884" alt="image" src="https://github.com/user-attachments/assets/ffdeeb5d-7451-4b17-8900-f4a478b23020" />


## ✨ Kopīgās iespējas

- **Galvenā izvēlne** ar animētiem mākoņiem, fona mūziku un skaņas efektiem
- **Spēles un tēla izvēle**: spēle (Circus / Don't Get Angry), 7 tēli, spēlētāja vārds un spēlētāju skaits
- **Vairāku spēlētāju spēle**: pārējie spēlētāji ir datora boti, un tēli neatkārtojas
- **Animācijas**: tēliem ir Idle, Walk, Run, Hurt, Happy un Victory animācijas
- **Pauze** (Esc): Continue, Leaderboard, Settings, Main Menu
- **Uzvaras ekrāns** ar uzvarētāja avatāru un konfeti
- **Leaderboard**: katrai spēlei savs saraksts

<!-- 📸 Šeit ieliec ekrānuzņēmumu ar tēla izvēli, kur redzams spēles izvēles saraksts (Circus / Don't Get Angry) -->
<img width="1581" height="884" alt="image" src="https://github.com/user-attachments/assets/0ffbb58a-750e-400c-8582-7825e02494a0" />


## 🎪 Cirks

- 40 laukumi ap cirka arēnu, 1–7 spēlētāji
- **Labie laukumi**: `+3` (aizskrien uz priekšu) un `AGAIN` (met vēlreiz)
- **Sliktie laukumi**: `-3` (atkāpjas atpakaļ) un `SKIP` (izlaiž gājienu)
- Ja uzmet vairāk nekā vajag līdz finišam, atlikušos soļus iet atpakaļ

<!-- Šeit ieliec ekrānuzņēmumu ar spēles laukumu (cirka arēna ar tēliem) -->
<img width="1580" height="883" alt="image" src="https://github.com/user-attachments/assets/8c5bec57-8aa1-4f59-90bd-e3373da721fa" />


## 🍭 Don't Get Angry (Riču raču)

Spēle notiek uz šokolādes kūkas saldumu karalistē: cepumu laukumi, piparkūku mājiņas, saldējuma koki un cukurvates jūra.

- 2–4 spēlētāji, katram 4 figūras savā krāsā (zemeņu, piparmētru, citronu, melleņu)
- Lai izietu no mājām, jāuzmet **6**. Ar 6 met vēlreiz
- Ja uz laukuma nav nevienas figūras, ir 3 mēģinājumi uzmest 6
- Figūru izvēlas ar klikšķi: pacelsies tā figūra, ar kuru var iet, un zelta aplis parāda, kur tā nonāks
- Uzkāpjot uz pretinieka figūras, tā tiek **izsista** un aizskrien atpakaļ uz mājām
- Finišā jāiekļūst precīzi. Uzvar tas, kurš pirmais ieved visas 4 figūras

**Īpašie laukumi:**

| Laukums | Darbība |
|---|---|
| 🚀 Rocket | aizlec 3 laukumus uz priekšu |
| 🍬 Sugar Wind | met vēlreiz |
| 🍯 Caramel | nākamais gājiens tiek izlaists |
| 🍫 Chocolate Slide | noslīd 3 laukumus atpakaļ |

<!-- 📸 Šeit ieliec ekrānuzņēmumu ar Don't Get Angry laukumu, kad figūras jau ir uz ceļa -->
<img width="1581" height="888" alt="image" src="https://github.com/user-attachments/assets/bb74dbc9-a5f6-467a-bd59-a7385705c160" />


<!-- 📸 Šeit ieliec ekrānuzņēmumu ar Don't Get Angry uzvaras ekrānu -->


## ⚙️ Iestatījumi

- Mūzikas un skaņas efektu skaļums
- Dziesmas pārslēgšana
- Izšķirtspēja un pilnekrāna režīms
- Grafikas kvalitāte (Low / Medium / High)
- Reset: atjauno sākotnējos iestatījumus

<!-- Šeit ieliec ekrānuzņēmumu ar Settings logu -->
<img width="1577" height="883" alt="image" src="https://github.com/user-attachments/assets/837a70c1-0de3-4d6f-b232-248e877e88f5" />


## 🏆 Sasniegumi un punkti

Leaderboard sadaļā ir divas cilnes: **CIRCUS** un **DON'T GET ANGRY**. Katrai spēlei savi rezultāti, un ar **CLEAR** var notīrīt tikai atvērtās spēles rezultātus.

```
Cirks:           Punkti = 1000 − 1 par katru sekundi − 50 par katru slikto laukumu
Don't Get Angry: Punkti = 1000 − 1 par katru sekundi − 50 par katru slikto laukumu + 25 par katru izsisto figūru
```

Leaderboardā ieraksta uzvarētāju (arī tad, ja tas ir bots).

<!-- 📸 Šeit ieliec JAUNU ekrānuzņēmumu ar Leaderboard (ar cilnēm CIRCUS / DON'T GET ANGRY) -->
<img width="889" height="505" alt="image" src="https://github.com/user-attachments/assets/0700a0db-86c2-4a9b-a14c-29a79d0cbf78" />


## 🎮 Vadība

| Darbība | Taustiņš |
|---|---|
| Mest kauliņu | Klikšķis uz kauliņa |
| Izvēlēties figūru (Don't Get Angry) | Klikšķis uz figūras |
| Pauze | `Esc` |


## 📦 Versijas

| Versija | Izmaiņas |
|---|---|
| v1.0.0 | Cirka spēle, izvēlne, iestatījumi, leaderboard |
| v2.0.0 | Jauna spēle Don't Get Angry, spēles izvēle, atsevišķi leaderboardi abām spēlēm |


## 👤 Autors

**Rihards Mikuts**
