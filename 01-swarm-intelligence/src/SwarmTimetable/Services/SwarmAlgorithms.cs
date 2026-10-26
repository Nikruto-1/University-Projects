using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace SwarmTimetable
{
    public class Room
    {
        public string Name { get; private set; }
        public int Capacity { get; private set; }

        public Room(string name, int capacity)
        {
            Name = name;
            Capacity = capacity;
        }
    }

    public class Lesson
    {
        public string Subject { get; private set; }
        public string Teacher { get; private set; }
        public string Group { get; private set; }
        public int Students { get; private set; }
        public HashSet<int> UnavailableSlots { get; private set; }

        public Lesson(string subject, string teacher, string group, int students, params int[] unavailableSlots)
        {
            Subject = subject;
            Teacher = teacher;
            Group = group;
            Students = students;
            UnavailableSlots = new HashSet<int>(unavailableSlots);
        }
    }

    public struct Swap
    {
        public int I;
        public int J;

        public Swap(int i, int j)
        {
            I = i;
            J = j;
        }
    }

    public class OptimizationResult
    {
        public int[] BestPermutation { get; set; }
        public int BestViolations { get; set; }
        public List<int> History { get; set; }

        public OptimizationResult(int[] bestPermutation, int bestViolations, List<int> history)
        {
            BestPermutation = bestPermutation;
            BestViolations = bestViolations;
            History = history;
        }
    }

    public static class TimetableProblem
    {
        public static readonly Room[] Rooms =
        {
            new Room("A-101", 30),
            new Room("A-205", 45),
            new Room("Lab-301", 65)
        };

        public static readonly string[] Slots =
        {
            "Пн 08:30", "Пн 10:25", "Пн 12:20",
            "Вт 08:30", "Вт 10:25", "Вт 12:20",
            "Ср 08:30", "Ср 10:25", "Ср 12:20"
        };

        public static readonly Lesson[] Lessons =
        {
            new Lesson("Обчислювальний інтелект", "В1", "Г1", 28, 2),
            new Lesson("Бази даних",              "В2", "Г1", 38, 4),
            new Lesson("Комп'ютерні мережі",      "В3", "Г1", 42, 0),
            new Lesson("Математичні методи",      "В4", "Г1", 58, 5),
            new Lesson("Програмування",           "В5", "Г1", 52, 7),

            new Lesson("Обчислювальний інтелект", "В1", "Г2", 32, 1),
            new Lesson("Бази даних",              "В2", "Г2", 40, 3),
            new Lesson("Комп'ютерні мережі",      "В3", "Г2", 44, 6),
            new Lesson("Математичні методи",      "В4", "Г2", 55, 8),
            new Lesson("Програмування",           "В5", "Г2", 50, 0),

            new Lesson("Обчислювальний інтелект", "В1", "Г3", 29, 4),
            new Lesson("Бази даних",              "В2", "Г3", 41, 2),
            new Lesson("Комп'ютерні мережі",      "В3", "Г3", 35, 5),
            new Lesson("Математичні методи",      "В4", "Г3", 60, 1),
            new Lesson("Програмування",           "В5", "Г3", 48, 6),

            new Lesson("Кібербезпека",            "В6", "Г1", 30, 6),
            new Lesson("Кібербезпека",            "В6", "Г2", 30, 2),
            new Lesson("Кібербезпека",            "В6", "Г3", 30, 7)
        };

        public static int AssignmentCount
        {
            get { return Rooms.Length * Slots.Length; }
        }

        public static void DecodeAssignment(int assignment, out int slot, out int room)
        {
            slot = assignment / Rooms.Length;
            room = assignment % Rooms.Length;
        }

        // Оцінка якості: менше значення краще. 0 означає коректний розклад.
        // Перестановочне представлення гарантує унікальність пари "час-аудиторія",
        // але перевірка конфлікту аудиторії залишена для повноти моделі.
        public static int Evaluate(int[] permutation)
        {
            int violations = 0;
            int lessonCount = Lessons.Length;

            for (int i = 0; i < lessonCount; i++)
            {
                int slot, room;
                DecodeAssignment(permutation[i], out slot, out room);

                if (Rooms[room].Capacity < Lessons[i].Students)
                    violations++;

                if (Lessons[i].UnavailableSlots.Contains(slot))
                    violations++;
            }

            for (int i = 0; i < lessonCount; i++)
            {
                int slotI, roomI;
                DecodeAssignment(permutation[i], out slotI, out roomI);

                for (int j = i + 1; j < lessonCount; j++)
                {
                    int slotJ, roomJ;
                    DecodeAssignment(permutation[j], out slotJ, out roomJ);

                    if (slotI != slotJ)
                        continue;

                    if (roomI == roomJ)
                        violations++; // одна аудиторія одночасно

                    if (Lessons[i].Teacher == Lessons[j].Teacher)
                        violations++; // один викладач одночасно

                    if (Lessons[i].Group == Lessons[j].Group)
                        violations++; // одна група одночасно
                }
            }

            return violations;
        }

        public static int[] RandomPermutation(Random random)
        {
            int[] p = Enumerable.Range(0, AssignmentCount).ToArray();
            for (int i = p.Length - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                int temp = p[i];
                p[i] = p[j];
                p[j] = temp;
            }
            return p;
        }

        public static int[] Copy(int[] source)
        {
            int[] result = new int[source.Length];
            Array.Copy(source, result, source.Length);
            return result;
        }

        public static List<Swap> SwapsTo(int[] from, int[] target)
        {
            int[] current = Copy(from);
            int[] position = new int[current.Length];

            for (int i = 0; i < current.Length; i++)
                position[current[i]] = i;

            List<Swap> swaps = new List<Swap>();

            for (int i = 0; i < current.Length; i++)
            {
                if (current[i] == target[i])
                    continue;

                int j = position[target[i]];
                swaps.Add(new Swap(i, j));

                int valueI = current[i];
                int valueJ = current[j];
                current[i] = valueJ;
                current[j] = valueI;
                position[valueI] = j;
                position[valueJ] = i;
            }

            return swaps;
        }

        public static int[] ApplySwaps(int[] source, List<Swap> swaps)
        {
            int[] result = Copy(source);
            foreach (Swap s in swaps)
            {
                int temp = result[s.I];
                result[s.I] = result[s.J];
                result[s.J] = temp;
            }
            return result;
        }

        public static int[] MutateBySwaps(int[] source, Random random, int swapsCount)
        {
            int[] result = Copy(source);
            for (int k = 0; k < swapsCount; k++)
            {
                int i = random.Next(result.Length);
                int j = random.Next(result.Length);
                int temp = result[i];
                result[i] = result[j];
                result[j] = temp;
            }
            return result;
        }
    }

    public static class SwarmAlgorithms
    {
        private class Particle
        {
            public int[] Position;
            public int[] BestPosition;
            public int BestScore;
            public List<Swap> Velocity;
        }

        private class FoodSource
        {
            public int[] Position;
            public int Score;
            public int Trials;
        }

        public static OptimizationResult PSO(int seed, int particles, int iterations,
            double w, double c1, double c2)
        {
            Random random = new Random(seed);
            List<Particle> swarm = new List<Particle>();

            int[] globalBest = null;
            int globalScore = int.MaxValue;

            for (int i = 0; i < particles; i++)
            {
                int[] p = TimetableProblem.RandomPermutation(random);
                int score = TimetableProblem.Evaluate(p);

                Particle particle = new Particle
                {
                    Position = p,
                    BestPosition = TimetableProblem.Copy(p),
                    BestScore = score,
                    Velocity = new List<Swap>()
                };

                swarm.Add(particle);

                if (score < globalScore)
                {
                    globalScore = score;
                    globalBest = TimetableProblem.Copy(p);
                }
            }

            List<int> history = new List<int> { globalScore };
            double pPersonal = Math.Min(1.0, c1 / (c1 + c2 + 1.0));
            double pGlobal = Math.Min(1.0, c2 / (c1 + c2 + 1.0));

            for (int it = 0; it < iterations; it++)
            {
                foreach (Particle particle in swarm)
                {
                    List<Swap> toPersonal = TimetableProblem.SwapsTo(
                        particle.Position, particle.BestPosition);
                    List<Swap> toGlobal = TimetableProblem.SwapsTo(
                        particle.Position, globalBest);

                    List<Swap> newVelocity = new List<Swap>();

                    foreach (Swap s in toPersonal)
                        if (random.NextDouble() < pPersonal)
                            newVelocity.Add(s);

                    foreach (Swap s in toGlobal)
                        if (random.NextDouble() < pGlobal)
                            newVelocity.Add(s);

                    if (particle.Velocity.Count > 0 && random.NextDouble() < w)
                    {
                        int take = Math.Max(1, (int)(particle.Velocity.Count * w));
                        take = Math.Min(take, particle.Velocity.Count);
                        for (int k = 0; k < take; k++)
                            newVelocity.Add(particle.Velocity[k]);
                    }

                    // Невелика випадкова компонента для збереження різноманітності.
                    if (random.NextDouble() < 0.15)
                        newVelocity.Add(new Swap(
                            random.Next(TimetableProblem.AssignmentCount),
                            random.Next(TimetableProblem.AssignmentCount)));

                    int[] newPosition = TimetableProblem.ApplySwaps(
                        particle.Position, newVelocity);
                    int score = TimetableProblem.Evaluate(newPosition);

                    particle.Position = newPosition;
                    particle.Velocity = newVelocity.Take(20).ToList();

                    if (score <= particle.BestScore)
                    {
                        particle.BestScore = score;
                        particle.BestPosition = TimetableProblem.Copy(newPosition);

                        if (score < globalScore)
                        {
                            globalScore = score;
                            globalBest = TimetableProblem.Copy(newPosition);
                        }
                    }
                }

                history.Add(globalScore);
            }

            return new OptimizationResult(globalBest, globalScore, history);
        }

        public static OptimizationResult ABC(int seed, int colonySize, int iterations, int limit)
        {
            Random random = new Random(seed);
            List<FoodSource> sources = new List<FoodSource>();
            int[] best = null;
            int bestScore = int.MaxValue;

            for (int i = 0; i < colonySize; i++)
            {
                int[] p = TimetableProblem.RandomPermutation(random);
                int score = TimetableProblem.Evaluate(p);
                sources.Add(new FoodSource { Position = p, Score = score, Trials = 0 });

                if (score < bestScore)
                {
                    bestScore = score;
                    best = TimetableProblem.Copy(p);
                }
            }

            List<int> history = new List<int> { bestScore };

            for (int it = 0; it < iterations; it++)
            {
                // 1. Робочі бджоли.
                for (int i = 0; i < sources.Count; i++)
                {
                    FoodSource source = sources[i];
                    int[] candidate = TimetableProblem.MutateBySwaps(
                        source.Position, random, random.Next(1, 3));
                    int score = TimetableProblem.Evaluate(candidate);

                    if (score <= source.Score)
                    {
                        source.Position = candidate;
                        source.Score = score;
                        source.Trials = 0;
                    }
                    else
                    {
                        source.Trials++;
                    }

                    if (source.Score < bestScore)
                    {
                        bestScore = source.Score;
                        best = TimetableProblem.Copy(source.Position);
                    }
                }

                // 2. Бджоли-спостерігачі: рулетковий вибір джерела.
                double[] weights = sources.Select(s => 1.0 / (1.0 + s.Score)).ToArray();
                double total = weights.Sum();

                for (int k = 0; k < colonySize; k++)
                {
                    double r = random.NextDouble() * total;
                    double cumulative = 0.0;
                    int index = sources.Count - 1;

                    for (int i = 0; i < sources.Count; i++)
                    {
                        cumulative += weights[i];
                        if (r <= cumulative)
                        {
                            index = i;
                            break;
                        }
                    }

                    FoodSource source = sources[index];
                    int[] candidate = TimetableProblem.MutateBySwaps(
                        source.Position, random, random.Next(1, 4));
                    int score = TimetableProblem.Evaluate(candidate);

                    if (score <= source.Score)
                    {
                        source.Position = candidate;
                        source.Score = score;
                        source.Trials = 0;
                    }
                    else
                    {
                        source.Trials++;
                    }

                    if (source.Score < bestScore)
                    {
                        bestScore = source.Score;
                        best = TimetableProblem.Copy(source.Position);
                    }
                }

                // 3. Розвідники: заміна джерел, що "застрягли".
                foreach (FoodSource source in sources)
                {
                    if (source.Trials >= limit)
                    {
                        source.Position = TimetableProblem.RandomPermutation(random);
                        source.Score = TimetableProblem.Evaluate(source.Position);
                        source.Trials = 0;

                        if (source.Score < bestScore)
                        {
                            bestScore = source.Score;
                            best = TimetableProblem.Copy(source.Position);
                        }
                    }
                }

                history.Add(bestScore);
            }

            return new OptimizationResult(best, bestScore, history);
        }

        public static OptimizationResult CuckooSearch(int seed, int nestsCount,
            int iterations, double pa, double lambda)
        {
            Random random = new Random(seed);
            List<int[]> nests = new List<int[]>();
            List<int> scores = new List<int>();
            int[] best = null;
            int bestScore = int.MaxValue;

            for (int i = 0; i < nestsCount; i++)
            {
                int[] p = TimetableProblem.RandomPermutation(random);
                int score = TimetableProblem.Evaluate(p);
                nests.Add(p);
                scores.Add(score);

                if (score < bestScore)
                {
                    bestScore = score;
                    best = TimetableProblem.Copy(p);
                }
            }

            List<int> history = new List<int> { bestScore };

            for (int it = 0; it < iterations; it++)
            {
                // Генерація нових "зозуль" за важкохвостим (Levy-подібним) кроком.
                for (int i = 0; i < nestsCount; i++)
                {
                    double u = Math.Max(1e-9, random.NextDouble());
                    int swapsCount = (int)Math.Pow(1.0 / u, 1.0 / lambda);
                    swapsCount = Math.Max(1, Math.Min(8, swapsCount));

                    int[] candidate = TimetableProblem.MutateBySwaps(
                        nests[i], random, swapsCount);
                    int score = TimetableProblem.Evaluate(candidate);

                    int j = random.Next(nestsCount);
                    if (score < scores[j])
                    {
                        nests[j] = candidate;
                        scores[j] = score;

                        if (score < bestScore)
                        {
                            bestScore = score;
                            best = TimetableProblem.Copy(candidate);
                        }
                    }
                }

                // Відкидання частки pa найгірших гнізд.
                int abandonCount = Math.Max(1, (int)(pa * nestsCount));
                int[] worst = Enumerable.Range(0, nestsCount)
                    .OrderByDescending(i => scores[i])
                    .Take(abandonCount)
                    .ToArray();

                foreach (int index in worst)
                {
                    int[] candidate = TimetableProblem.MutateBySwaps(
                        best, random, random.Next(2, 7));
                    int score = TimetableProblem.Evaluate(candidate);
                    nests[index] = candidate;
                    scores[index] = score;

                    if (score < bestScore)
                    {
                        bestScore = score;
                        best = TimetableProblem.Copy(candidate);
                    }
                }

                history.Add(bestScore);
            }

            return new OptimizationResult(best, bestScore, history);
        }
    }
}
