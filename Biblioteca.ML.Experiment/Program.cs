using Microsoft.ML;
using Microsoft.ML.Data;
using Microsoft.ML.Trainers;

// Parametrii experimentului
const int TopK = 5;
const int PragC2 = 10;
const int PragC3 = 15;

var ml = new MLContext(seed: 1);

Console.WriteLine("======================================");
Console.WriteLine("PROIECT DSBD - INTREBAREA 2");
Console.WriteLine("Experiment: recomandari personalizate");
Console.WriteLine("======================================");

// 1. Incarcarea datelor
var path = Path.Combine(
    AppContext.BaseDirectory, "book-ratings.csv");

IDataView data = ml.Data.LoadFromTextFile<BookRating>(
    path, hasHeader: true, separatorChar: ',');

var ratings = ml.Data
    .CreateEnumerable<BookRating>(data, reuseRowObject: false)
    .ToList();

// O singura evaluare pentru fiecare pereche cititor-carte
ratings = ratings
    .GroupBy(r => new { r.UserId, r.BookId })
    .Select(g => new BookRating
    {
        UserId = g.Key.UserId,
        BookId = g.Key.BookId,
        Rating = g.Average(r => r.Rating)
    })
    .ToList();

Console.WriteLine($"Total evaluari: {ratings.Count}");
Console.WriteLine($"Total cititori: {ratings.Select(r => r.UserId).Distinct().Count()}");
Console.WriteLine($"Total carti evaluate: {ratings.Select(r => r.BookId).Distinct().Count()}");

// 2. Impartirea datelor: aproximativ 80% train, 20% test
var random = new Random(1);

var train = new List<BookRating>();
var test = new List<BookRating>();

foreach (var group in ratings.GroupBy(r => r.UserId))
{
    var shuffled = group
        .OrderBy(r => random.Next())
        .ToList();

    int testCount = shuffled.Count > 1
        ? Math.Max(1, (int)Math.Round(shuffled.Count * 0.2))
        : 0;

    test.AddRange(shuffled.Take(testCount));
    train.AddRange(shuffled.Skip(testCount));
}

Console.WriteLine($"Evaluari antrenare: {train.Count}");
Console.WriteLine($"Evaluari testare: {test.Count}");

// 3. Antrenarea modelului MatrixFactorization
var trainData = ml.Data.LoadFromEnumerable(train);

var options = new MatrixFactorizationTrainer.Options
{
    MatrixColumnIndexColumnName = "UserKey",
    MatrixRowIndexColumnName = "BookKey",
    LabelColumnName = "Label",
    NumberOfIterations = 20,
    ApproximationRank = 16
};

var pipeline = ml.Transforms.Conversion
    .MapValueToKey("UserKey", "UserId")
    .Append(ml.Transforms.Conversion
        .MapValueToKey("BookKey", "BookId"))
    .Append(ml.Recommendation()
        .Trainers.MatrixFactorization(options));

Console.WriteLine("\nAntrenarea modelului...");

var model = pipeline.Fit(trainData);

var engine = ml.Model
    .CreatePredictionEngine<BookRating, BookRatingPrediction>(
        model);

// 4. Regula R1 - popularitatea cartilor
var popularity = train
    .GroupBy(r => r.BookId)
    .ToDictionary(g => g.Key, g => g.Count());

var allBooks = ratings
    .Select(r => r.BookId)
    .Distinct()
    .OrderBy(id => id)
    .ToList();

// 5. Evaluarile cunoscute ale fiecarui cititor
var trainByUser = train
    .GroupBy(r => r.UserId)
    .ToDictionary(
        g => g.Key,
        g => g.Select(r => r.BookId).ToHashSet());

// 6. Calcularea preciziei
double totalC1 = 0;
double totalC2 = 0;
double totalC3 = 0;

int usersCount = 0;
int usersMLC2 = 0;
int usersMLC3 = 0;

foreach (var userGroup in test.GroupBy(r => r.UserId))
{
    float userId = userGroup.Key;

    var ratedBooks = trainByUser.TryGetValue(
        userId, out var knownBooks)
        ? knownBooks
        : new HashSet<float>();

    int ratingsCount = ratedBooks.Count;

    // Cartile relevante sunt cele cu minimum 4 stele
    var relevantBooks = userGroup
        .Where(r => r.Rating >= 4)
        .Select(r => r.BookId)
        .ToHashSet();

    // Excludem cartile deja evaluate
    var candidates = allBooks
        .Where(b => !ratedBooks.Contains(b))
        .ToList();

    if (candidates.Count < TopK)
        continue;

    // C1 - recomandari prin regula R1
    var recR1 = candidates
        .OrderByDescending(b =>
            popularity.GetValueOrDefault(b, 0))
        .ThenBy(b => b)
        .Take(TopK)
        .ToList();

    // Recomandari personalizate
    var recML = candidates
        .Select(bookId => new
        {
            BookId = bookId,
            Score = engine.Predict(new BookRating
            {
                UserId = userId,
                BookId = bookId
            }).Score
        })
        .Where(r => float.IsFinite(r.Score))
        .OrderByDescending(r => r.Score)
        .ThenBy(r => r.BookId)
        .Take(TopK)
        .Select(r => r.BookId)
        .ToList();

    // C2 - prag de 10 evaluari
    bool useMLC2 = ratingsCount >= PragC2
        && recML.Count == TopK;

    var recC2 = useMLC2 ? recML : recR1;

    // C3 - prag de 15 evaluari
    bool useMLC3 = ratingsCount >= PragC3
        && recML.Count == TopK;

    var recC3 = useMLC3 ? recML : recR1;

    if (useMLC2)
        usersMLC2++;

    if (useMLC3)
        usersMLC3++;

    totalC1 += Precision(recR1, relevantBooks);
    totalC2 += Precision(recC2, relevantBooks);
    totalC3 += Precision(recC3, relevantBooks);

    usersCount++;
}

if (usersCount == 0)
{
    Console.WriteLine("Nu exista cititori eligibili pentru testare.");
    return;
}

// 7. Calcularea rezultatelor finale
double precisionC1 = totalC1 / usersCount;
double precisionC2 = totalC2 / usersCount;
double precisionC3 = totalC3 / usersCount;

Console.WriteLine("\n======================================");
Console.WriteLine("REZULTATELE EXPERIMENTULUI");
Console.WriteLine("======================================");

Console.WriteLine($"Cititori testati: {usersCount}");

Console.WriteLine($"\nC1 - R1: Precision@5 = {precisionC1:P2}");
Console.WriteLine($"C2 - Prag 10: Precision@5 = {precisionC2:P2}");
Console.WriteLine($"C3 - Prag 15: Precision@5 = {precisionC3:P2}");

Console.WriteLine($"\nCititori cu recomandari ML in C2: {usersMLC2}");
Console.WriteLine($"Cititori cu recomandari ML in C3: {usersMLC3}");

// 8. Determinarea configuratiei castigatoare
var results = new[]
{
    (Name: "C1 - Regula R1", Value: precisionC1),
    (Name: "C2 - Prag 10", Value: precisionC2),
    (Name: "C3 - Prag 15", Value: precisionC3)
};

var winner = results
    .OrderByDescending(r => r.Value)
    .First();

Console.WriteLine("\n======================================");
Console.WriteLine($"Configuratia castigatoare: {winner.Name}");
Console.WriteLine($"Precizia obtinuta: {winner.Value:P2}");
Console.WriteLine("======================================");

// Functia de calcul Precision@5
double Precision(
    List<float> recommendations,
    HashSet<float> relevantBooks)
{
    int hits = recommendations
        .Count(b => relevantBooks.Contains(b));

    return hits / (double)TopK;
}

// Clasele necesare pentru ML.NET
public class BookRating
{
    [LoadColumn(0)]
    public float UserId { get; set; }

    [LoadColumn(1)]
    public float BookId { get; set; }

    [LoadColumn(2), ColumnName("Label")]
    public float Rating { get; set; }
}
public class BookRatingPrediction
{
    public float Score { get; set; }
}