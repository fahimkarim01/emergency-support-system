using EmergencySupport.Core;

namespace EmergencySupport.Data.Seed;

public static class SampleAccounts
{
    public const string Domain = "@example.com";
    public const string AdminEmail = "farhana.islam" + Domain;
    public const string OperatorEmail = "tanvir.ahmed" + Domain;
    public const string ResponderEmail = "rafiqul.hasan" + Domain;
    public const string CitizenEmail = "nusrat.jahan" + Domain;
}

public sealed record Place(string Bn, string En, double Lat, double Lon, string Division, string District, int Weight);
public sealed record Person(string Email, string Name, string Role, string Phone, string Address, ResponderUnit? Unit = null, double? Lat = null, double? Lon = null);

public static class SampleData
{
    public static readonly Place[] Places =
    [
        new("ধানমন্ডি ২৭", "Dhanmondi 27", 23.7561, 90.3772, "Dhaka", "Dhaka", 6),
        new("মিরপুর ১০ গোলচত্বর", "Mirpur 10", 23.8070, 90.3688, "Dhaka", "Dhaka", 6),
        new("উত্তরা ৭ নম্বর সেক্টর", "Uttara Sector 7", 23.8752, 90.3990, "Dhaka", "Dhaka", 5),
        new("গুলশান ২ নম্বর গোলচত্বর", "Gulshan 2", 23.7925, 90.4140, "Dhaka", "Dhaka", 4),
        new("বনানী ১১ নম্বর রোড", "Banani Road 11", 23.7937, 90.4066, "Dhaka", "Dhaka", 3),
        new("মতিঝিল শাপলা চত্বর", "Motijheel", 23.7330, 90.4172, "Dhaka", "Dhaka", 5),
        new("মোহাম্মদপুর বাস স্ট্যান্ড", "Mohammadpur", 23.7662, 90.3586, "Dhaka", "Dhaka", 4),
        new("তেজগাঁও শিল্প এলাকা", "Tejgaon", 23.7640, 90.3920, "Dhaka", "Dhaka", 3),
        new("সদরঘাট", "Sadarghat", 23.7104, 90.4074, "Dhaka", "Dhaka", 3),
        new("ফার্মগেট", "Farmgate", 23.7561, 90.3896, "Dhaka", "Dhaka", 4),
        new("শাহবাগ মোড়", "Shahbagh", 23.7389, 90.3957, "Dhaka", "Dhaka", 3),
        new("মালিবাগ রেলগেট", "Malibagh", 23.7497, 90.4130, "Dhaka", "Dhaka", 3),
        new("বাড্ডা", "Badda", 23.7806, 90.4258, "Dhaka", "Dhaka", 3),
        new("রামপুরা ব্রিজ", "Rampura", 23.7611, 90.4247, "Dhaka", "Dhaka", 3),
        new("খিলগাঁও তালতলা", "Khilgaon", 23.7507, 90.4289, "Dhaka", "Dhaka", 2),
        new("যাত্রাবাড়ী", "Jatrabari", 23.7104, 90.4349, "Dhaka", "Dhaka", 4),
        new("কমলাপুর", "Kamalapur", 23.7314, 90.4258, "Dhaka", "Dhaka", 2),
        new("বসুন্ধরা আবাসিক এলাকা", "Bashundhara R/A", 23.8193, 90.4526, "Dhaka", "Dhaka", 2),
        new("সাভার বাজার", "Savar Bazar", 23.8583, 90.2667, "Dhaka", "Dhaka", 2),
        new("আশুলিয়া", "Ashulia", 23.8872, 90.3176, "Dhaka", "Dhaka", 2),
        new("কেরানীগঞ্জ", "Keraniganj", 23.6941, 90.3731, "Dhaka", "Dhaka", 2),
        new("গাজীপুর চৌরাস্তা", "Gazipur Chowrasta", 23.9999, 90.4203, "Dhaka", "Gazipur", 3),
        new("টঙ্গী স্টেশন রোড", "Tongi", 23.8897, 90.4010, "Dhaka", "Gazipur", 3),
        new("নারায়ণগঞ্জ চাষাঢ়া", "Narayanganj", 23.6238, 90.5000, "Dhaka", "Narayanganj", 3),
        new("আগ্রাবাদ", "Agrabad", 22.3270, 91.8120, "Chattogram", "Chattogram", 3),
        new("জিইসি মোড়", "GEC Circle", 22.3586, 91.8214, "Chattogram", "Chattogram", 3),
        new("বহদ্দারহাট", "Bahaddarhat", 22.3744, 91.8296, "Chattogram", "Chattogram", 2),
        new("দামপাড়া", "Dampara", 22.3419, 91.8183, "Chattogram", "Chattogram", 2),
        new("হালিশহর", "Halishahar", 22.3330, 91.7728, "Chattogram", "Chattogram", 2),
        new("কক্সবাজার লাবণী পয়েন্ট", "Laboni Point, Cox's Bazar", 21.4272, 91.9818, "Chattogram", "Cox's Bazar", 2),
        new("কুমিল্লা কান্দিরপাড়", "Kandirpar, Cumilla", 23.4607, 91.1809, "Chattogram", "Cumilla", 2),
        new("ফেনী ট্রাংক রোড", "Feni", 23.0159, 91.3976, "Chattogram", "Feni", 1),
        new("সিলেট জিন্দাবাজার", "Zindabazar, Sylhet", 24.8940, 91.8687, "Sylhet", "Sylhet", 2),
        new("আম্বরখানা", "Amberkhana", 24.9046, 91.8693, "Sylhet", "Sylhet", 2),
        new("রাজশাহী সাহেব বাজার", "Shaheb Bazar, Rajshahi", 24.3667, 88.6000, "Rajshahi", "Rajshahi", 2),
        new("বগুড়া সাতমাথা", "Satmatha, Bogura", 24.8465, 89.3773, "Rajshahi", "Bogura", 2),
        new("খুলনা সোনাডাঙ্গা", "Sonadanga, Khulna", 22.8097, 89.5374, "Khulna", "Khulna", 2),
        new("খালিশপুর", "Khalishpur", 22.8068, 89.5450, "Khulna", "Khulna", 1),
        new("যশোর চৌরাস্তা", "Jashore", 23.1664, 89.2081, "Khulna", "Jashore", 1),
        new("বরিশাল লঞ্চঘাট", "Barishal Launch Ghat", 22.7010, 90.3535, "Barishal", "Barishal", 2),
        new("রংপুর মডার্ন মোড়", "Modern Mor, Rangpur", 25.7439, 89.2752, "Rangpur", "Rangpur", 2),
        new("ময়মনসিংহ গাঙ্গিনারপাড়", "Ganginarpar, Mymensingh", 24.7471, 90.4203, "Mymensingh", "Mymensingh", 2)
    ];

    private static readonly string[] MaleFirst =
    [
        "Rafiqul", "Mahmudul", "Tanvir", "Arif", "Shakil", "Imran", "Nayeem", "Sabbir", "Jahid", "Kamrul", "Rubel", "Fahim", "Mehedi", "Shohag", "Ashraful",
        "Tariqul", "Anisur", "Faisal", "Rakibul", "Masud", "Zubayer", "Sohel", "Nasir", "Habib", "Shamim", "Alamgir", "Monir", "Biplob", "Rezaul", "Saiful"
    ];

    private static readonly string[] FemaleFirst =
    [
        "Nusrat", "Sumaiya", "Tasnim", "Rumana", "Shabnam", "Afrin", "Sharmin", "Jannatul", "Nasrin", "Taslima", "Sadia", "Ritu", "Laboni", "Mousumi", "Popy",
        "Rokeya", "Shirin", "Farzana", "Mahfuza", "Tahmina", "Halima", "Nazma", "Rehana", "Shamima"
    ];

    private static readonly string[] MaleLast =
    [
        "Ahmed", "Hossain", "Rahman", "Islam", "Khan", "Chowdhury", "Uddin", "Mia", "Sarker", "Talukder", "Mondal", "Karim", "Sheikh", "Bhuiyan", "Siddique", "Haque", "Das", "Roy", "Biswas", "Majumder"
    ];

    private static readonly string[] FemaleLast =
    [
        "Akter", "Begum", "Khatun", "Jahan", "Sultana", "Islam", "Chowdhury", "Rahman", "Parvin", "Das", "Roy", "Yasmin", "Ferdous", "Haque"
    ];

    private static string Phone(Random rng)
    {
        var prefixes = new[] { "13", "14", "15", "16", "17", "18", "19" };
        return "+8801" + prefixes[rng.Next(prefixes.Length)][1] + string.Concat(Enumerable.Range(0, 8).Select(_ => rng.Next(10)));
    }

    private static readonly (string Name, string Email, ResponderUnit Unit, double Lat, double Lon, string Base)[] ResponderSeeds =
    [
        ("Rafiqul Hasan", SampleAccounts.ResponderEmail, ResponderUnit.Ambulance, 23.7470, 90.3760, "Dhanmondi"),
        ("Sadia Akter", "sadia.akter" + SampleAccounts.Domain, ResponderUnit.Ambulance, 23.7925, 90.4140, "Gulshan"),
        ("Kamal Uddin", "kamal.uddin" + SampleAccounts.Domain, ResponderUnit.Ambulance, 23.8050, 90.3640, "Mirpur"),
        ("Imran Hossain", "imran.hossain" + SampleAccounts.Domain, ResponderUnit.Fire, 23.7335, 90.4165, "Motijheel"),
        ("Lamia Sultana", "lamia.sultana" + SampleAccounts.Domain, ResponderUnit.Fire, 23.8069, 90.3687, "Mirpur"),
        ("Shamim Reza", "shamim.reza" + SampleAccounts.Domain, ResponderUnit.Police, 23.8759, 90.3795, "Uttara"),
        ("Tasnim Ferdous", "tasnim.ferdous" + SampleAccounts.Domain, ResponderUnit.Police, 23.7937, 90.4066, "Banani"),
        ("Joy Das", "joy.das" + SampleAccounts.Domain, ResponderUnit.Rescue, 23.7662, 90.3590, "Mohammadpur"),
        ("Mizanur Rahman", "mizanur.rahman" + SampleAccounts.Domain, ResponderUnit.Ambulance, 22.3586, 91.8214, "Chattogram"),
        ("Shafiq Alam", "shafiq.alam" + SampleAccounts.Domain, ResponderUnit.Fire, 22.3270, 91.8120, "Chattogram"),
        ("Parvez Chowdhury", "parvez.chowdhury" + SampleAccounts.Domain, ResponderUnit.Rescue, 22.3419, 91.8183, "Chattogram"),
        ("Abdul Mannan", "abdul.mannan" + SampleAccounts.Domain, ResponderUnit.Ambulance, 24.8940, 91.8687, "Sylhet"),
        ("Shahin Alam", "shahin.alam" + SampleAccounts.Domain, ResponderUnit.Ambulance, 24.3667, 88.6000, "Rajshahi"),
        ("Rubel Mia", "rubel.mia" + SampleAccounts.Domain, ResponderUnit.Fire, 22.8097, 89.5374, "Khulna"),
        ("Nazmul Haque", "nazmul.haque" + SampleAccounts.Domain, ResponderUnit.Rescue, 22.7010, 90.3535, "Barishal"),
        ("Sohel Rana", "sohel.rana" + SampleAccounts.Domain, ResponderUnit.Police, 25.7439, 89.2752, "Rangpur")
    ];

    public static List<Person> People()
    {
        var rng = new Random(20260101);
        var list = new List<Person>
        {
            new(SampleAccounts.AdminEmail, "Farhana Islam", Roles.Admin, "+8801711000001", "Control room, Shahbagh, Dhaka"),
            new("masud.rana" + SampleAccounts.Domain, "Masud Rana", Roles.Admin, "+8801811000002", "Control room, Shahbagh, Dhaka"),
            new(SampleAccounts.OperatorEmail, "Tanvir Ahmed", Roles.Operator, "+8801911000003", "Control room, Shahbagh, Dhaka"),
            new("mehnaz.chowdhury" + SampleAccounts.Domain, "Mehnaz Chowdhury", Roles.Operator, "+8801611000004", "Control room, Shahbagh, Dhaka"),
            new("nabil.rahman" + SampleAccounts.Domain, "Nabil Rahman", Roles.Operator, "+8801511000005", "Control room, Shahbagh, Dhaka"),
            new("ayesha.siddika" + SampleAccounts.Domain, "Ayesha Siddika", Roles.Operator, "+8801711000006", "Control room, Shahbagh, Dhaka")
        };
        foreach (var r in ResponderSeeds)
            list.Add(new Person(r.Email, r.Name, Roles.Responder, Phone(rng), $"{r.Base} station", r.Unit, r.Lat, r.Lon));

        var used = new HashSet<string>(list.Select(p => p.Email));
        used.Add(SampleAccounts.CitizenEmail);
        list.Add(new Person(SampleAccounts.CitizenEmail, "Nusrat Jahan", Roles.Citizen, Phone(rng), "বাড়ি ১২, রোড ৫, ধানমন্ডি, ঢাকা"));
        while (list.Count(p => p.Role == Roles.Citizen) < 44)
        {
            var female = rng.Next(100) < 45;
            var first = female ? FemaleFirst[rng.Next(FemaleFirst.Length)] : MaleFirst[rng.Next(MaleFirst.Length)];
            var last = female ? FemaleLast[rng.Next(FemaleLast.Length)] : MaleLast[rng.Next(MaleLast.Length)];
            var email = $"{first}.{last}".ToLowerInvariant() + (rng.Next(3) == 0 ? rng.Next(10, 99).ToString() : "") + SampleAccounts.Domain;
            if (!used.Add(email)) continue;
            var place = Places[rng.Next(Places.Length)];
            list.Add(new Person(email, $"{first} {last}", Roles.Citizen, Phone(rng), $"বাড়ি {rng.Next(1, 80)}, {place.Bn}"));
        }
        return list;
    }

    public static readonly Dictionary<IncidentCategory, int> CategoryWeights = new()
    {
        [IncidentCategory.Medical] = 28, [IncidentCategory.Accident] = 22, [IncidentCategory.Police] = 14, [IncidentCategory.Fire] = 12,
        [IncidentCategory.WomenChildSafety] = 6, [IncidentCategory.Disaster] = 5, [IncidentCategory.Other] = 5,
        [IncidentCategory.WaterRescue] = 4, [IncidentCategory.MissingPerson] = 4
    };

    public static readonly Dictionary<IncidentCategory, string[]> Texts = new()
    {
        [IncidentCategory.Medical] =
        [
            "আমার বাবার হঠাৎ বুকে ব্যথা শুরু হয়েছে, ঘামছেন আর কথা বলতে কষ্ট হচ্ছে। দ্রুত অ্যাম্বুলেন্স লাগবে।",
            "স্ত্রীর প্রসব ব্যথা উঠেছে, প্রতি দুই মিনিট পরপর ব্যথা হচ্ছে। গাড়ি পাচ্ছি না, হাসপাতালে নিতে হবে।",
            "বাচ্চার প্রচণ্ড জ্বর ছিল, এখন খিঁচুনি দিয়ে নেতিয়ে পড়েছে। বয়স তিন বছর।",
            "বাসার সিঁড়ি থেকে পড়ে দাদির কোমরে প্রচণ্ড ব্যথা। উঠে দাঁড়াতে পারছেন না।",
            "রাস্তায় একজন মানুষ হঠাৎ অজ্ঞান হয়ে পড়ে গেছে। শ্বাস চলছে কিন্তু ডাকলে সাড়া দিচ্ছে না।",
            "Elderly patient with chest pain and shortness of breath. He is conscious but very weak.",
            "খাওয়ার পর মেয়ের মুখ আর ঠোঁট ফুলে যাচ্ছে, শ্বাস নিতে পারছে না। অ্যালার্জি মনে হচ্ছে।",
            "ডায়াবেটিসের রোগী, সকাল থেকে কিছু খায়নি। এখন কাঁপছে আর কথা এলোমেলো বলছে।"
        ],
        [IncidentCategory.Fire] =
        [
            "পাশের দোকানে আগুন লেগেছে, ধোঁয়ায় কিছু দেখা যাচ্ছে না। ভেতরে দুইজন আটকা আছে বলে মনে হচ্ছে।",
            "বাসার রান্নাঘরে গ্যাসের চুলা থেকে আগুন ধরে গেছে। সবাই বাইরে বেরিয়েছি, আগুন বাড়ছে।",
            "মিটার রুমে বিদ্যুতের তার থেকে আগুন লেগেছে। লাইন বন্ধ করা হয়েছে, কিন্তু ধোঁয়া বের হচ্ছে।",
            "Fire on the third floor of a residential building. The stairwell is filling with smoke.",
            "ফ্লাইওভারের নিচে একটা পিকআপ ভ্যানে আগুন ধরেছে, রাস্তায় যানজট লেগে গেছে।",
            "বস্তির একটা ঘর থেকে আগুন ছড়াচ্ছে, কয়েকটা পরিবার ঘর ছেড়ে বেরিয়ে এসেছে।"
        ],
        [IncidentCategory.Police] =
        [
            "পাশের ফ্ল্যাটে চুরির চেষ্টা হচ্ছে মনে হচ্ছে। ভেতরে মানুষ আছে, আমরা ছাদে উঠে গেছি।",
            "মোবাইল ছিনতাই করে একজন দৌড়ে পালিয়েছে। সিসিটিভিতে ছবি আছে, কেউ আহত হয়নি।",
            "দোকানের সামনে দুই দল মারামারি করছে, একজনের হাতে লোহার রড। অনেক মানুষ জড়ো হয়ে গেছে।",
            "বাস টার্মিনালের গেটে একটা ব্যাগ পড়ে আছে, কেউ নিচ্ছে না। মানুষ সরে যাচ্ছে।",
            "Group of men harassing students outside the coaching centre. A crowd is gathering.",
            "রাতে বাসার সামনে অচেনা কয়েকজন ঘোরাঘুরি করছে, গেট ধরে টানাটানি করছে।"
        ],
        [IncidentCategory.Accident] =
        [
            "বাস আর সিএনজির মুখোমুখি সংঘর্ষ হয়েছে। দুইজন আহত, রাস্তা আটকে গেছে।",
            "ট্রাকের ধাক্কায় রিকশা উল্টে গেছে। চালক জ্ঞান আছে কিন্তু কাঁধে খুব ব্যথা পেয়েছে।",
            "মোটরসাইকেল একজন পথচারীকে ধাক্কা দিয়েছে। মাথা থেকে রক্ত পড়ছে।",
            "Two cars collided at the junction. One driver cannot get out, his leg looks injured.",
            "ব্রিজের ঢালে সিএনজি উল্টে গেছে, ড্রাইভার ভেতরে আটকে আছে।",
            "রাস্তা পার হওয়ার সময় দ্রুতগতির বাইক ধাক্কা দিয়েছে। লোকটি নড়ছে না।",
            "ডেলিভারি ভ্যানের ধাক্কায় সাইকেল আরোহী পড়ে গেছেন, মাথায় আঘাত পেয়েছেন।"
        ],
        [IncidentCategory.Disaster] =
        [
            "ভারী বৃষ্টিতে রাস্তায় হাঁটুপানি জমেছে, একটা গাড়ি আটকে আছে। ভেতরে বয়স্ক মানুষ আছেন।",
            "বৃষ্টিতে দেয়াল ধসে একটা রিকশা চাপা পড়েছে। কেউ ভেতরে আছে কিনা বোঝা যাচ্ছে না।",
            "বড় একটা গাছ ভেঙে গাড়ির ওপর পড়েছে, সঙ্গে বিদ্যুতের তারও ছিঁড়ে ঝুলছে।",
            "নিচতলার ঘরে পানি ঢুকে পড়ছে, কয়েকটা পরিবারকে নিরাপদ জায়গায় সরাতে হবে।",
            "নির্মাণাধীন ভবনের মাচা ভেঙে পড়েছে, শ্রমিকরা আটকে থাকতে পারেন।"
        ],
        [IncidentCategory.Other] =
        [
            "ফুটপাতে ম্যানহোলের ঢাকনা নেই, রাতে কেউ পড়ে যেতে পারে।",
            "কারখানার দিক থেকে বিকট শব্দ শুনলাম, আশপাশের মানুষ আতঙ্কিত। কারণ বুঝতে পারছি না।",
            "রেলস্টেশনের কাছে একজন বৃদ্ধ পথ হারিয়ে ফেলেছেন, নিজের ঠিকানা বলতে পারছেন না।"
        ],
        [IncidentCategory.WomenChildSafety] =
        [
            "পাশের বাসা থেকে এক মহিলার চিৎকার শুনছি, স্বামী মারধর করছে বলে মনে হয়। দরজা বন্ধ।",
            "স্কুলের গেটের সামনে একজন অচেনা লোক একটা মেয়েকে জোর করে নিয়ে যেতে চাইছে।",
            "বাসের মধ্যে এক মেয়েকে কয়েকজন উত্ত্যক্ত করছে, মেয়েটি খুব ভয় পেয়েছে।",
            "A young girl is crying at the bus stop and says someone is following her."
        ],
        [IncidentCategory.MissingPerson] =
        [
            "আমার বৃদ্ধা মা বিকাল থেকে নিখোঁজ। স্মৃতিভ্রংশ আছে, গায়ে সবুজ শাড়ি ছিল।",
            "ছয় বছরের ছেলে বাজারে এসে হারিয়ে গেছে। নীল জামা পরা, নাম রিফাত।",
            "Our teenage daughter did not come back from tuition. Phone is switched off."
        ],
        [IncidentCategory.WaterRescue] =
        [
            "স্কুলের পেছনের পুকুরে একটা বাচ্চা পড়ে গিয়েছিল। তুলে আনা হয়েছে কিন্তু শ্বাস নিতে কষ্ট হচ্ছে।",
            "নদীতে গোসল করতে নেমে একজন ডুবে যাচ্ছে, আশপাশে সাঁতার জানা কেউ নেই।",
            "ছোট নৌকা উল্টে চারজন পানিতে পড়েছে, দুইজন সাঁতরে পাড়ে এসেছে।"
        ]
    };

    public static readonly string[] RejectReasons =
    [
        "একই ঘটনার অনুরোধ আগেও এসেছে।",
        "ফোন করে নিশ্চিত হওয়া গেছে, ভুল সংকেত ছিল।",
        "জরুরি অবস্থা নয়। স্থানীয় ওয়ার্ড অফিসে যোগাযোগ করার পরামর্শ দেওয়া হয়েছে।"
    ];

    public static readonly string[] Praise =
    [
        "অনেক তাড়াতাড়ি সাহায্য পেয়েছি, ধন্যবাদ।", "ওনারা শান্তভাবে সব সামলেছেন। অনেক উপকার হয়েছে।", "Fast response and very polite team.",
        "অ্যাম্বুলেন্স ঠিক সময়ে পৌঁছেছে, খুব ভালো লেগেছে।", "পুরো সময় ফোনে খবর দিয়েছেন, দুশ্চিন্তা কম হয়েছে।"
    ];

    public static readonly string[] Mixed =
    [ "সাহায্য পেয়েছি, তবে আসতে একটু দেরি হয়েছে।", "ভালো ছিল, শুধু প্রথমে ফোনে ধরতে একটু সময় লেগেছে।" ];

    public static readonly string[] Poor = ["অনেকক্ষণ অপেক্ষা করতে হয়েছে, দুইবার ফোন করেছি।", "দেরিতে এসেছে, তবে শেষ পর্যন্ত সাহায্য করেছেন।"];
}
