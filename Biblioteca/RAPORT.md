## 1. Întrebarea

Întrebarea 2: De la câte evaluări recomandările personale bat regula „cele mai populare”?

Scopul experimentului este identificarea pragului de evaluări
de la care utilizarea algoritmului MatrixFactorization oferă
recomandări mai precise decât regula R1, bazată pe popularitate.

Datele utilizate: book-ratings.csv

Configurațiile testate:

- C1: regula R1 – cărțile cu cele mai multe evaluări.
- C2: MatrixFactorization pentru cititorii cu minimum 10 evaluări, în caz contrar regula R1.
- C3: MatrixFactorization pentru cititorii cu minimum 15 evaluări, în caz contrar regula R1.

Datele au fost împărțite în două seturi:
- Antrenare: 5271 evaluări.
- Testare: 1328 evaluări.

Modelul MatrixFactorization utilizează 20 de iterații, ApproximationRank = 16 și seed = 1.

Măsura utilizată este Precision@5, calculată ca raport între numărul cărților relevante 
identificate în primele 5 recomandări și numărul total de recomandări.
O carte este considerată relevantă dacă are o evaluare de minimum 4 stele în setul de testare.

## 2. Rezultatele

| Configurația | Precision@5 | Cititori cu recomandări ML |
|---|---:|---:|
| C1 – Regula R1 | 8,53% | 0 |
| C2 – Prag 10 | 25,80% | 300 |
| C3 – Prag 15 | 24,80% | 271 |

Număr total de cititori testați: 300.

## 3. Concluzia și implementarea

- Configurația aleasă: C2 – prag de 10 evaluări.
- Motivul: configurația C2 a obținut cea mai mare precizie, de 25,80%, cu 17,27 puncte 
  procentuale peste C1 și cu 1 punct procentual peste C3.

Rezultatele arată că recomandările personalizate sunt mai eficiente decât regula bazată 
exclusiv pe popularitate pentru cititorii testați.

Implementarea în aplicație:

- Biblioteca.ML.Experiment/Program.cs:
  implementarea și evaluarea celor trei configurații.
- Biblioteca/Program.cs:
  modificarea endpoint-ului
  /api/v2/readers/{id}/recommendations pentru utilizarea pragului câștigător de 10 evaluări.
- Biblioteca/Models/RecommendationDto.cs:
  adăugarea proprietății Method, care indică metoda utilizată.
- Biblioteca/Services/RecommenderTrainer.cs:
  alinierea numărului de iterații la configurația experimentului.

Funcționalitatea a fost verificată pentru următorii cititori:

| Cititor | Nr. evaluări | Metoda utilizată |
|---|---:|---|
| 999 | 0 | R1 - Popularitate |
| 900 | 3 | R1 - Popularitate |
| 276 | 18 | MatrixFactorization |

Modelul din aplicație a fost reantrenat folosind datele disponibile în baza de date 
(6602 evaluări), obținând RMSE = 0,72.


## 4. Folosirea AI

- Instrumente folosite: ChatGPT.
- La ce pași: generare cod C#, corectarea erorilor codului, conturarea raportului.

Codul a fost introdus, executat și testat în Visual Studio, iar rezultatele au fost obținute 
prin rularea efectivă a experimentului și a aplicației.