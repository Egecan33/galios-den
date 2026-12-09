using GaliosDen.Core.Locale;

namespace GaliosDen.Core.Lineage
{
    // The name lists. Each pack has 42 given names (a mix of genders, short
    // and easy to say) and 16 house names that read well after "The House
    // of". They are written with their true spelling: every letter here is in
    // NameLetters.Drawn, which the glyph tests check against the font files.
    // No real dynasties, brands or famous people, and nothing that is a rude
    // word in another of the game's languages. The rival houses of the daily
    // board (Ashgrove, Merrow, Oriel, Thorne, Corvin, Dunmere, Larkspur,
    // Brack, Vey) are left out so the player's house never shares their name.
    public static partial class Names
    {
        // The first edition's lists. Kept exactly as they were: the Turkish pack
        // below must stay the same names in the same order, with their marks.
        private static readonly NamePack ClassicPack = new NamePack(
            string.Empty,
            new[]
            {
                "Aras", "Defne", "Kaan", "Selin", "Bora", "Ece", "Deniz", "Mert",
                "Ada", "Emir", "Nehir", "Tuna", "Ozan", "Arda", "Elif", "Zeynep",
                "Cem", "Derin", "Toprak", "Ilgaz", "Umay", "Batu", "Alp", "Ayla",
                "Bilge", "Lale", "Mira", "Peri", "Yaz", "Doruk", "Eren", "Kuzey",
                "Sarp", "Asya", "Ela", "Nil", "Inci", "Ruzgar", "Ekin", "Kerem",
                "Duru", "Tolga",
            },
            new[]
            {
                "Demir", "Kaya", "Yildiz", "Aydin", "Arslan", "Kurt", "Tekin", "Erdem",
                "Karaca", "Uzun", "Ates", "Tan", "Bayrak", "Akin", "Sezer", "Oral",
            });

        private static readonly NamePack EnglishPack = new NamePack(
            Languages.English,
            new[]
            {
                "Alden", "Rowan", "Edith", "Hugh", "Mabel", "Cedric", "Wren", "Osric",
                "Ivy", "Gareth", "Elsie", "Bram", "Hazel", "Tobias", "Maud", "Edmund",
                "Nell", "Piers", "Agnes", "Wystan", "Tamsin", "Roland", "Beatrix", "Giles",
                "Linnet", "Alaric", "Hester", "Jory", "Isolde", "Leofric", "Mercy", "Godwin",
                "Sybil", "Thane", "Ansel", "Cecily", "Robin", "Oswin", "Percy", "Faye",
                "Colm", "Daisy",
            },
            new[]
            {
                "Ashdown", "Hartwell", "Fairburn", "Penhallow", "Ravenhurst", "Wainwright", "Holloway", "Stonebridge",
                "Winterbourne", "Calloway", "Marchmont", "Whitlock", "Pemberton", "Aldridge", "Hargrave", "Oakhurst",
            });

        private static readonly NamePack TurkishPack = new NamePack(
            Languages.Turkish,
            new[]
            {
                "Aras", "Defne", "Kaan", "Selin", "Bora", "Ece", "Deniz", "Mert",
                "Ada", "Emir", "Nehir", "Tuna", "Ozan", "Arda", "Elif", "Zeynep",
                "Cem", "Derin", "Toprak", "Ilgaz", "Umay", "Batu", "Alp", "Ayla",
                "Bilge", "Lale", "Mira", "Peri", "Yaz", "Doruk", "Eren", "Kuzey",
                "Sarp", "Asya", "Ela", "Nil", "İnci", "Rüzgar", "Ekin", "Kerem",
                "Duru", "Tolga",
            },
            new[]
            {
                "Demir", "Kaya", "Yıldız", "Aydın", "Arslan", "Kurt", "Tekin", "Erdem",
                "Karaca", "Uzun", "Ateş", "Tan", "Bayrak", "Akın", "Sezer", "Oral",
            });

        private static readonly NamePack GermanPack = new NamePack(
            Languages.German,
            new[]
            {
                "Anselm", "Greta", "Lukas", "Frieda", "Konrad", "Liesel", "Jörg", "Ilse",
                "Volker", "Hedwig", "Jürgen", "Käthe", "Emil", "Lotte", "Veit", "Marta",
                "Otto", "Elke", "Rupert", "Hilde", "Falk", "Gerda", "Moritz", "Nele",
                "Oskar", "Thea", "Ulrich", "Bärbel", "Xaver", "Zita", "Till", "Ida",
                "Franz", "Gisela", "Benno", "Edda", "Sören", "Änne", "Günter", "Wilma",
                "Arno", "Lena",
            },
            new[]
            {
                "Falkenberg", "Rabenstein", "Eichwald", "Löwenfels", "Grünwald", "Wetterstein", "Eisenhardt", "Dornbusch",
                "Mühlbach", "Silberhorn", "Weißdorn", "Bärenfels", "Hirschberg", "Morgenstern", "Kaltenbach", "Ehrenfels",
            });

        private static readonly NamePack FrenchPack = new NamePack(
            Languages.French,
            new[]
            {
                "Aurèle", "Maëlle", "Lucien", "Margot", "Théo", "Élise", "Gaspard", "Inès",
                "Bastien", "Clémence", "Rémi", "Solène", "Étienne", "Agathe", "Maël", "Colette",
                "Yann", "Odile", "Firmin", "Apolline", "Jules", "Léonie", "Armand", "Blanche",
                "Côme", "Félix", "Noémie", "Octave", "Perrine", "Sylvain", "Thaïs", "Ulysse",
                "Zélie", "Céleste", "Éloi", "Gaël", "Héloïse", "Loïc", "Ninon", "Sidonie",
                "Tristan", "Bérénice",
            },
            new[]
            {
                "Valcourt", "Clairmont", "Fontenay", "Aubépine", "Duchêne", "Belleroche", "Sauveterre", "Grandval",
                "Froidmont", "Noirmont", "Épervier", "Aigremont", "Châtelain", "Boisclair", "Hautefeuille", "Mérival",
            });

        private static readonly NamePack SpanishPack = new NamePack(
            Languages.Spanish,
            new[]
            {
                "Álvaro", "Inés", "Mateo", "Lucía", "Íñigo", "Carmen", "Tomás", "Elvira",
                "Ramón", "Jimena", "Andrés", "Paloma", "Gonzalo", "Rocío", "Sancho", "Leonor",
                "Fermín", "Rodrigo", "Marisol", "Nuño", "Joaquín", "Begoña", "Martín", "Sol",
                "Julián", "Baltasar", "Noelia", "Ignacio", "Abril", "Simón", "Valeria", "Hernán",
                "Nieves", "Octavio", "Pilar", "Raúl", "Teresa", "Úrsula", "Vicente", "Adrián",
                "Belén", "Mencía",
            },
            new[]
            {
                "Villalobos", "Aguilar", "Peñalver", "Salvatierra", "Robledo", "Zaldívar", "Belmonte", "Carvajal",
                "Figueroa", "Quiroga", "Saavedra", "Ulloa", "Zúñiga", "Torreblanca", "Castañeda", "Rocamora",
            });

        private static readonly NamePack ItalianPack = new NamePack(
            Languages.Italian,
            new[]
            {
                "Alessio", "Bianca", "Cosimo", "Ettore", "Fiamma", "Gaspare", "Ilaria", "Jacopo",
                "Livia", "Marcello", "Nives", "Orlando", "Perla", "Quirino", "Rosalba", "Sandro",
                "Tecla", "Ubaldo", "Viola", "Zeno", "Agnese", "Bruno", "Chiara", "Dario",
                "Fosco", "Gemma", "Ivo", "Mirella", "Niccolò", "Olimpia", "Pietro", "Saverio",
                "Tosca", "Valerio", "Aurelio", "Corrado", "Donata", "Isotta", "Leandro", "Matilde",
                "Giosuè", "Sveva",
            },
            new[]
            {
                "Castelvecchio", "Roccaforte", "Serravalle", "Montalto", "Torrebruna", "Spadaro", "Caravello", "Lanfranchi",
                "Vallerosa", "Cantalupo", "Fioravanti", "Belfiore", "Pietrasanta", "Montelupo", "Torregrossa", "Selvaggi",
            });

        private static readonly NamePack PortuguesePack = new NamePack(
            Languages.Portuguese,
            new[]
            {
                "Afonso", "Beatriz", "Caetano", "Diogo", "Estêvão", "Filipa", "Gonçalo", "Inês",
                "João", "Lídia", "Martim", "Otávio", "Pedro", "Rui", "Simão", "Telma",
                "Violante", "Brás", "Duarte", "Eulália", "Fernão", "Graça", "Henrique", "Isaura",
                "Joaquim", "Luís", "Madalena", "Nuno", "Olívia", "Raquel", "Sebastião", "Tomé",
                "Vasco", "Aurora", "Catarina", "Dinis", "Fausto", "Lourenço", "Mafalda", "Tiago",
                "Valentim", "Amélia",
            },
            new[]
            {
                "Bandeira", "Medeiros", "Monteiro", "Figueiredo", "Vasconcelos", "Guimarães", "Falcão", "Brandão",
                "Simões", "Azevedo", "Lacerda", "Meireles", "Valadares", "Nóbrega", "Castelo Branco", "Alvarenga",
            });

        // In the order of Languages.All. Declared last: it reads the packs above.
        private static readonly NamePack[] PackTable =
        {
            EnglishPack, TurkishPack, GermanPack, FrenchPack, SpanishPack, ItalianPack, PortuguesePack,
        };
    }
}
