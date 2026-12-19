namespace EmergencySupport.Web.Api;

public sealed record District(string Id, string En, string Bn, double Lat, double Lon);
public sealed record Division(string Id, string En, string Bn, double Lat, double Lon, District[] Districts);
public sealed record EmergencyNumber(string Number, string Key, string Group);

public static class Bangladesh
{
    public static readonly Division[] Divisions =
    [
        new("dhaka", "Dhaka", "ঢাকা", 23.8103, 90.4125,
        [
            new("dhaka", "Dhaka", "ঢাকা", 23.8103, 90.4125), new("gazipur", "Gazipur", "গাজীপুর", 24.0023, 90.4264),
            new("narayanganj", "Narayanganj", "নারায়ণগঞ্জ", 23.6238, 90.5000), new("narsingdi", "Narsingdi", "নরসিংদী", 23.9322, 90.7151),
            new("manikganj", "Manikganj", "মানিকগঞ্জ", 23.8617, 90.0003), new("munshiganj", "Munshiganj", "মুন্সিগঞ্জ", 23.5422, 90.5305),
            new("kishoreganj", "Kishoreganj", "কিশোরগঞ্জ", 24.4449, 90.7766), new("tangail", "Tangail", "টাঙ্গাইল", 24.2513, 89.9167),
            new("faridpur", "Faridpur", "ফরিদপুর", 23.6070, 89.8429), new("gopalganj", "Gopalganj", "গোপালগঞ্জ", 23.0051, 89.8266),
            new("madaripur", "Madaripur", "মাদারীপুর", 23.1641, 90.1897), new("rajbari", "Rajbari", "রাজবাড়ী", 23.7574, 89.6444),
            new("shariatpur", "Shariatpur", "শরীয়তপুর", 23.2423, 90.4348)
        ]),
        new("chattogram", "Chattogram", "চট্টগ্রাম", 22.3569, 91.7832,
        [
            new("chattogram", "Chattogram", "চট্টগ্রাম", 22.3569, 91.7832), new("coxs-bazar", "Cox's Bazar", "কক্সবাজার", 21.4272, 92.0058),
            new("cumilla", "Cumilla", "কুমিল্লা", 23.4607, 91.1809), new("feni", "Feni", "ফেনী", 23.0159, 91.3976),
            new("noakhali", "Noakhali", "নোয়াখালী", 22.8696, 91.0995), new("lakshmipur", "Lakshmipur", "লক্ষ্মীপুর", 22.9447, 90.8282),
            new("chandpur", "Chandpur", "চাঁদপুর", 23.2333, 90.6713), new("brahmanbaria", "Brahmanbaria", "ব্রাহ্মণবাড়িয়া", 23.9571, 91.1119),
            new("khagrachhari", "Khagrachhari", "খাগড়াছড়ি", 23.1193, 91.9847), new("rangamati", "Rangamati", "রাঙ্গামাটি", 22.7324, 92.2985),
            new("bandarban", "Bandarban", "বান্দরবান", 22.1953, 92.2184)
        ]),
        new("rajshahi", "Rajshahi", "রাজশাহী", 24.3745, 88.6042,
        [
            new("rajshahi", "Rajshahi", "রাজশাহী", 24.3745, 88.6042), new("bogura", "Bogura", "বগুড়া", 24.8465, 89.3773),
            new("pabna", "Pabna", "পাবনা", 24.0064, 89.2372), new("sirajganj", "Sirajganj", "সিরাজগঞ্জ", 24.4534, 89.7006),
            new("natore", "Natore", "নাটোর", 24.4206, 89.0000), new("naogaon", "Naogaon", "নওগাঁ", 24.7936, 88.9318),
            new("chapainawabganj", "Chapainawabganj", "চাঁপাইনবাবগঞ্জ", 24.5965, 88.2775), new("joypurhat", "Joypurhat", "জয়পুরহাট", 25.0968, 89.0227)
        ]),
        new("khulna", "Khulna", "খুলনা", 22.8456, 89.5403,
        [
            new("khulna", "Khulna", "খুলনা", 22.8456, 89.5403), new("bagerhat", "Bagerhat", "বাগেরহাট", 22.6602, 89.7895),
            new("satkhira", "Satkhira", "সাতক্ষীরা", 22.7185, 89.0705), new("jashore", "Jashore", "যশোর", 23.1664, 89.2081),
            new("narail", "Narail", "নড়াইল", 23.1725, 89.5127), new("magura", "Magura", "মাগুরা", 23.4873, 89.4199),
            new("jhenaidah", "Jhenaidah", "ঝিনাইদহ", 23.5448, 89.1539), new("kushtia", "Kushtia", "কুষ্টিয়া", 23.9013, 89.1205),
            new("chuadanga", "Chuadanga", "চুয়াডাঙ্গা", 23.6401, 88.8418), new("meherpur", "Meherpur", "মেহেরপুর", 23.7622, 88.6318)
        ]),
        new("barishal", "Barishal", "বরিশাল", 22.7010, 90.3535,
        [
            new("barishal", "Barishal", "বরিশাল", 22.7010, 90.3535), new("bhola", "Bhola", "ভোলা", 22.6859, 90.6482),
            new("patuakhali", "Patuakhali", "পটুয়াখালী", 22.3596, 90.3299), new("pirojpur", "Pirojpur", "পিরোজপুর", 22.5791, 89.9759),
            new("jhalokati", "Jhalokati", "ঝালকাঠি", 22.6406, 90.1987), new("barguna", "Barguna", "বরগুনা", 22.1591, 90.1126)
        ]),
        new("sylhet", "Sylhet", "সিলেট", 24.8949, 91.8687,
        [
            new("sylhet", "Sylhet", "সিলেট", 24.8949, 91.8687), new("moulvibazar", "Moulvibazar", "মৌলভীবাজার", 24.4829, 91.7774),
            new("habiganj", "Habiganj", "হবিগঞ্জ", 24.3745, 91.4156), new("sunamganj", "Sunamganj", "সুনামগঞ্জ", 25.0658, 91.3950)
        ]),
        new("rangpur", "Rangpur", "রংপুর", 25.7439, 89.2752,
        [
            new("rangpur", "Rangpur", "রংপুর", 25.7439, 89.2752), new("dinajpur", "Dinajpur", "দিনাজপুর", 25.6279, 88.6332),
            new("gaibandha", "Gaibandha", "গাইবান্ধা", 25.3297, 89.5430), new("kurigram", "Kurigram", "কুড়িগ্রাম", 25.8054, 89.6361),
            new("lalmonirhat", "Lalmonirhat", "লালমনিরহাট", 25.9923, 89.2847), new("nilphamari", "Nilphamari", "নীলফামারী", 25.9318, 88.8560),
            new("panchagarh", "Panchagarh", "পঞ্চগড়", 26.3411, 88.5542), new("thakurgaon", "Thakurgaon", "ঠাকুরগাঁও", 26.0337, 88.4616)
        ]),
        new("mymensingh", "Mymensingh", "ময়মনসিংহ", 24.7471, 90.4203,
        [
            new("mymensingh", "Mymensingh", "ময়মনসিংহ", 24.7471, 90.4203), new("jamalpur", "Jamalpur", "জামালপুর", 24.9375, 89.9372),
            new("netrokona", "Netrokona", "নেত্রকোণা", 24.8703, 90.7279), new("sherpur", "Sherpur", "শেরপুর", 25.0204, 90.0152)
        ])
    ];

    public static readonly EmergencyNumber[] Numbers =
    [
        new("999", "national", "emergency"),
        new("102", "fire", "emergency"),
        new("109", "women_children", "protection"),
        new("1098", "child", "protection"),
        new("16263", "health", "health"),
        new("333", "info", "information"),
        new("1090", "weather", "information")
    ];
}
