using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.NetworkInformation;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Net;
using System.Threading;
using System.Timers;
using System.Security.Cryptography;
using System.Text;

namespace UltraChromiumBrowser.Services
{
    public class CoresVPNService : IDisposable
    {
        private bool _isConnected = false;
        private bool _isConnecting = false;
        private VPNServer _currentServer;
        private readonly List<VPNServer> _availableServers;
        private readonly HttpClient _httpClient;
        private Process _vpnProcess;
        private System.Timers.Timer _speedTestTimer;
        private readonly Random _random = new Random();

        public bool IsConnected => _isConnected;
        public bool IsConnecting => _isConnecting;
        public VPNServer CurrentServer => _currentServer;
        public string ConnectionStatus => _isConnected ? "🛡️ CoresVPN Active" : "🛡️ CoresVPN Offline";
        public TimeSpan ConnectionDuration { get; private set; }
        public long DataTransferred { get; private set; }

        // Authentication Properties
        public bool IsAuthenticated => _currentUser != null;
        public VPNUser CurrentUser => _currentUser;
        public string AuthenticationStatus => IsAuthenticated ? $"🔐 Logged in as {_currentUser.Username}" : "🔐 Not authenticated";

        private VPNUser _currentUser;
        private readonly Dictionary<string, VPNUser> _lifetimeUsers;

        public CoresVPNService()
        {
            _httpClient = new HttpClient();
            _httpClient.Timeout = TimeSpan.FromSeconds(10);
            _availableServers = InitializeServers();
            AssignServerCoordinates(_availableServers);
            _lifetimeUsers = InitializeLifetimeUsers();

            // Initialize AI speed testing
            InitializeAISpeedTesting();

            // Start periodic speed updates
            StartPeriodicSpeedUpdates();
        }

        private readonly Dictionary<string, (double Lat, double Lng)> _countryCoordinates = new Dictionary<string, (double, double)>
        {
            // Asia
            ["AF"] = (34.5553, 69.2075), // Afghanistan - Kabul
            ["AM"] = (40.0691, 45.0382), // Armenia - Yerevan
            ["AZ"] = (40.4093, 49.8671), // Azerbaijan - Baku
            ["BH"] = (26.2235, 50.5876), // Bahrain - Manama
            ["BD"] = (23.8103, 90.4125), // Bangladesh - Dhaka
            ["BT"] = (27.4712, 89.6339), // Bhutan - Thimphu
            ["BN"] = (4.9031, 114.9398), // Brunei
            ["KH"] = (11.5621, 104.8885), // Cambodia - Phnom Penh
            ["CN"] = (39.9042, 116.4074), // China - Beijing
            ["HK"] = (22.3193, 114.1694), // Hong Kong
            ["IN"] = (28.6139, 77.2090), // India - Delhi
            ["ID"] = (-6.2088, 106.8456), // Indonesia - Jakarta
            ["IR"] = (35.6892, 51.3890), // Iran - Tehran
            ["IQ"] = (33.3152, 44.3661), // Iraq - Baghdad
            ["IL"] = (32.0853, 34.7818), // Israel - Tel Aviv
            ["JP"] = (35.6762, 139.6503), // Japan - Tokyo
            ["JO"] = (31.9632, 35.9304), // Jordan - Amman
            ["KZ"] = (51.1605, 71.4704), // Kazakhstan - Nur-Sultan
            ["KW"] = (29.3117, 47.4818), // Kuwait
            ["KG"] = (42.8746, 74.5698), // Kyrgyzstan - Bishkek
            ["LA"] = (17.9757, 102.6331), // Laos - Vientiane
            ["LB"] = (33.8938, 35.5018), // Lebanon - Beirut
            ["MY"] = (3.1390, 101.6869), // Malaysia - Kuala Lumpur
            ["MV"] = (3.2028, 73.2207), // Maldives - Malé
            ["MN"] = (47.8864, 106.9057), // Mongolia - Ulaanbaatar
            ["MM"] = (16.8661, 96.1951), // Myanmar - Yangon
            ["NP"] = (27.7172, 85.3240), // Nepal - Kathmandu
            ["KP"] = (39.0392, 125.7625), // North Korea - Pyongyang
            ["OM"] = (23.5880, 58.3829), // Oman - Muscat
            ["PK"] = (33.6844, 73.0479), // Pakistan - Islamabad
            ["PS"] = (31.7683, 35.2137), // Palestine
            ["PH"] = (14.5995, 120.9842), // Philippines - Manila
            ["QA"] = (25.3548, 51.1839), // Qatar - Doha
            ["SA"] = (24.7136, 46.6753), // Saudi Arabia - Riyadh
            ["SG"] = (1.3521, 103.8198), // Singapore
            ["KR"] = (37.5665, 126.9780), // South Korea - Seoul
            ["LK"] = (6.9271, 79.8612), // Sri Lanka - Colombo
            ["SY"] = (33.5138, 36.2765), // Syria - Damascus
            ["TW"] = (25.0330, 121.5654), // Taiwan - Taipei
            ["TJ"] = (38.5598, 68.7870), // Tajikistan - Dushanbe
            ["TH"] = (13.7563, 100.5018), // Thailand - Bangkok
            ["TL"] = (-8.8742, 125.7275), // Timor-Leste - Dili
            ["TR"] = (39.9334, 32.8597), // Turkey - Ankara
            ["TM"] = (37.9601, 58.3261), // Turkmenistan - Ashgabat
            ["AE"] = (24.4539, 54.3773), // UAE - Abu Dhabi
            ["UZ"] = (41.2995, 69.2401), // Uzbekistan - Tashkent
            ["VN"] = (21.0278, 105.8342), // Vietnam - Hanoi
            ["YE"] = (15.3694, 44.2010), // Yemen - Sana'a

            // Europe
            ["AL"] = (41.3275, 19.8187), // Albania - Tirana
            ["AD"] = (42.5462, 1.6016), // Andorra - Andorra la Vella
            ["AT"] = (48.2082, 16.3738), // Austria - Vienna
            ["BY"] = (53.9045, 27.5615), // Belarus - Minsk
            ["BE"] = (50.8503, 4.3517), // Belgium - Brussels
            ["BA"] = (43.8563, 18.4131), // Bosnia - Sarajevo
            ["BG"] = (42.6977, 23.3219), // Bulgaria - Sofia
            ["HR"] = (45.8150, 15.9819), // Croatia - Zagreb
            ["CY"] = (35.1264, 33.4299), // Cyprus - Nicosia
            ["CZ"] = (50.0755, 14.4378), // Czech Republic - Prague
            ["DK"] = (55.6761, 12.5683), // Denmark - Copenhagen
            ["EE"] = (59.4370, 24.7536), // Estonia - Tallinn
            ["FI"] = (60.1699, 24.9384), // Finland - Helsinki
            ["FR"] = (48.8566, 2.3522), // France - Paris
            ["GE"] = (41.7167, 44.7833), // Georgia - Tbilisi
            ["DE"] = (52.5200, 13.4050), // Germany - Berlin
            ["GR"] = (37.9838, 23.7275), // Greece - Athens
            ["HU"] = (47.4979, 19.0402), // Hungary - Budapest
            ["IS"] = (64.1466, -21.9426), // Iceland - Reykjavik
            ["IE"] = (53.3498, -6.2603), // Ireland - Dublin
            ["IT"] = (41.9028, 12.4964), // Italy - Rome
            ["LV"] = (56.9496, 24.1052), // Latvia - Riga
            ["LI"] = (47.1410, 9.5209), // Liechtenstein - Vaduz
            ["LT"] = (54.6872, 25.2797), // Lithuania - Vilnius
            ["LU"] = (49.6116, 6.1319), // Luxembourg
            ["MT"] = (35.8989, 14.5146), // Malta - Valletta
            ["MD"] = (47.0105, 28.8638), // Moldova - Chisinau
            ["MC"] = (43.7384, 7.4246), // Monaco
            ["ME"] = (42.4304, 19.2594), // Montenegro - Podgorica
            ["NL"] = (52.3676, 4.9041), // Netherlands - Amsterdam
            ["MK"] = (41.9981, 21.4254), // North Macedonia - Skopje
            ["NO"] = (59.9139, 10.7522), // Norway - Oslo
            ["PL"] = (52.2297, 21.0122), // Poland - Warsaw
            ["PT"] = (38.7223, -9.1393), // Portugal - Lisbon
            ["RO"] = (44.4268, 26.1025), // Romania - Bucharest
            ["RU"] = (55.7558, 37.6176), // Russia - Moscow
            ["SM"] = (43.9424, 12.4578), // San Marino
            ["RS"] = (44.7866, 20.4489), // Serbia - Belgrade
            ["SK"] = (48.1486, 17.1077), // Slovakia - Bratislava
            ["SI"] = (46.0569, 14.5058), // Slovenia - Ljubljana
            ["ES"] = (40.4168, -3.7038), // Spain - Madrid
            ["SE"] = (59.3293, 18.0686), // Sweden - Stockholm
            ["CH"] = (46.9481, 7.4474), // Switzerland - Bern
            ["UA"] = (50.4501, 30.5234), // Ukraine - Kyiv
            ["GB"] = (51.5074, -0.1278), // United Kingdom - London
            ["VA"] = (41.9029, 12.4534), // Vatican City

            // Africa
            ["DZ"] = (36.7538, 3.0588), // Algeria - Algiers
            ["AO"] = (-8.8147, 13.2302), // Angola - Luanda
            ["BJ"] = (6.3703, 2.3912), // Benin - Porto-Novo
            ["BW"] = (-24.6282, 25.9231), // Botswana - Gaborone
            ["BF"] = (12.3714, -1.5197), // Burkina Faso - Ouagadougou
            ["BI"] = (-3.3614, 29.3599), // Burundi - Bujumbura
            ["CM"] = (3.8480, 11.5021), // Cameroon - Yaoundé
            ["CV"] = (14.9330, -23.5133), // Cape Verde - Praia
            ["CF"] = (4.3947, 18.5582), // Central African Republic - Bangui
            ["TD"] = (12.1348, 15.0557), // Chad - N'Djamena
            ["KM"] = (-11.7172, 43.2473), // Comoros - Moroni
            ["CD"] = (-4.4419, 15.2663), // Congo (Kinshasa) - Kinshasa
            ["CG"] = (-4.2634, 15.2429), // Congo (Brazzaville)
            ["CI"] = (6.8276, -5.2893), // Côte d'Ivoire - Yamoussoukro
            ["DJ"] = (11.8251, 42.5903), // Djibouti
            ["EG"] = (30.0444, 31.2357), // Egypt - Cairo
            ["GQ"] = (3.7500, 8.7833), // Equatorial Guinea - Malabo
            ["ER"] = (15.3229, 38.9251), // Eritrea - Asmara
            ["SZ"] = (-26.3054, 31.1367), // Eswatini - Mbabane
            ["ET"] = (9.1450, 38.7379), // Ethiopia - Addis Ababa
            ["GA"] = (0.3901, 9.4544), // Gabon - Libreville
            ["GM"] = (13.4549, -16.5790), // Gambia - Banjul
            ["GH"] = (5.6037, -0.1870), // Ghana - Accra
            ["GN"] = (9.6412, -13.5784), // Guinea - Conakry
            ["GW"] = (11.8636, -15.5977), // Guinea-Bissau - Bissau
            ["KE"] = (-1.2864, 36.8172), // Kenya - Nairobi
            ["LS"] = (-29.3632, 27.5144), // Lesotho - Maseru
            ["LR"] = (6.3005, -10.7970), // Liberia - Monrovia
            ["LY"] = (32.8872, 13.1913), // Libya - Tripoli
            ["MG"] = (-18.8792, 47.5079), // Madagascar - Antananarivo
            ["MW"] = (-13.9626, 33.7741), // Malawi - Lilongwe
            ["ML"] = (12.6392, -8.0029), // Mali - Bamako
            ["MR"] = (18.0735, -15.9582), // Mauritania - Nouakchott
            ["MU"] = (-20.1609, 57.5012), // Mauritius - Port Louis
            ["MA"] = (33.9716, -5.3647), // Morocco - Rabat
            ["MZ"] = (-25.8918, 32.6051), // Mozambique - Maputo
            ["NA"] = (-22.5609, 17.0658), // Namibia - Windhoek
            ["NE"] = (13.5116, 2.1254), // Niger - Niamey
            ["NG"] = (9.0765, 7.3986), // Nigeria - Abuja
            ["RW"] = (-1.9403, 29.8739), // Rwanda - Kigali
            ["ST"] = (0.3302, 6.7333), // São Tomé and Príncipe
            ["SN"] = (14.6928, -17.4467), // Senegal - Dakar
            ["SC"] = (-4.6796, 55.4920), // Seychelles - Victoria
            ["SL"] = (8.4606, -11.7799), // Sierra Leone - Freetown
            ["SO"] = (2.0469, 45.3182), // Somalia - Mogadishu
            ["ZA"] = (-25.7479, 28.2293), // South Africa - Pretoria
            ["SS"] = (4.8594, 31.5713), // South Sudan - Juba
            ["SD"] = (15.5007, 32.5599), // Sudan - Khartoum
            ["TZ"] = (-6.7924, 39.2083), // Tanzania - Dodoma
            ["TG"] = (6.1725, 1.2314), // Togo - Lomé
            ["TN"] = (36.8065, 10.1815), // Tunisia - Tunis
            ["UG"] = (0.3476, 32.5825), // Uganda - Kampala
            ["ZM"] = (-15.3875, 28.3228), // Zambia - Lusaka
            ["ZW"] = (-17.8252, 31.0335), // Zimbabwe - Harare

            // North America
            ["CA"] = (45.4215, -75.6972), // Canada - Ottawa
            ["US"] = (38.8951, -77.0369), // United States - Washington DC
            ["MX"] = (19.4326, -99.1332), // Mexico - Mexico City

            // South America
            ["AR"] = (-34.6118, -58.3963), // Argentina - Buenos Aires
            ["BO"] = (-16.4897, -68.1193), // Bolivia - La Paz
            ["BR"] = (-15.8267, -47.9218), // Brazil - Brasília
            ["CL"] = (-33.4489, -70.6693), // Chile - Santiago
            ["CO"] = (4.7110, -74.0721), // Colombia - Bogotá
            ["EC"] = (-0.1807, -78.4678), // Ecuador - Quito
            ["GY"] = (6.8013, -58.1551), // Guyana - Georgetown
            ["PY"] = (-25.2637, -57.5759), // Paraguay - Asunción
            ["PE"] = (-12.0464, -77.0428), // Peru - Lima
            ["SR"] = (5.8520, -55.2038), // Suriname - Paramaribo
            ["UY"] = (-34.9011, -56.1645), // Uruguay - Montevideo
            ["VE"] = (10.5061, -66.9146), // Venezuela - Caracas

            // Oceania
            ["AU"] = (-35.2809, 149.1300), // Australia - Canberra
            ["FJ"] = (-18.1416, 178.4419), // Fiji - Suva
            ["KI"] = (-0.5477, 166.9209), // Kiribati - South Tarawa
            ["MH"] = (7.1315, 171.1845), // Marshall Islands - Majuro
            ["FM"] = (6.9248, 158.1610), // Micronesia - Palikir
            ["NR"] = (-0.5477, 166.9209), // Nauru
            ["NZ"] = (-41.2865, 174.7762), // New Zealand - Wellington
            ["PW"] = (7.5148, 134.5825), // Palau - Ngerulmud
            ["PG"] = (-9.4438, 147.1803), // Papua New Guinea - Port Moresby
            ["WS"] = (-13.7590, -172.1046), // Samoa - Apia
            ["SB"] = (-9.4456, 159.9729), // Solomon Islands - Honiara
            ["TO"] = (-21.1393, -175.2049), // Tonga - Nuku'alofa
            ["TV"] = (-8.5198, 179.1984), // Tuvalu - Funafuti
            ["VU"] = (-17.7333, 168.3167), // Vanuatu - Port Vila
        };

        private void AssignServerCoordinates(List<VPNServer> servers)
        {
            foreach (var server in servers)
            {
                if (_countryCoordinates.TryGetValue(server.Country, out var coords))
                {
                    server.Latitude = coords.Lat;
                    server.Longitude = coords.Lng;

                    // Add small random variation for servers in the same country
                    var random = new Random(server.Id.GetHashCode());
                    server.Latitude += (random.NextDouble() - 0.5) * 2; // ±1 degree variation
                    server.Longitude += (random.NextDouble() - 0.5) * 2; // ±1 degree variation
                }
            }
        }

        private List<VPNServer> InitializeServers()
        {
            var servers = new List<VPNServer>
            {
                // ASIA - Complete Asian Server Coverage
                // Afghanistan
                new VPNServer { Id = "af-kabul", Name = "Afghanistan", Country = "AF", City = "Kabul", Flag = "🇦🇫", Region = "Asia", IPAddress = "203.135.0.1", Ping = 145, Load = 35, IsPremium = false },
                new VPNServer { Id = "af-kandahar", Name = "Afghanistan (Kandahar)", Country = "AF", City = "Kandahar", Flag = "🇦🇫", Region = "Asia", IPAddress = "203.135.1.1", Ping = 148, Load = 28, IsPremium = false },

                // Armenia
                new VPNServer { Id = "am-yerevan", Name = "Armenia", Country = "AM", City = "Yerevan", Flag = "🇦🇲", Region = "Asia", IPAddress = "217.113.0.1", Ping = 95, Load = 32, IsPremium = false },

                // Azerbaijan
                new VPNServer { Id = "az-baku", Name = "Azerbaijan", Country = "AZ", City = "Baku", Flag = "🇦🇿", Region = "Asia", IPAddress = "217.14.0.1", Ping = 88, Load = 38, IsPremium = false },

                // Bahrain
                new VPNServer { Id = "bh-manama", Name = "Bahrain", Country = "BH", City = "Manama", Flag = "🇧🇭", Region = "Asia", IPAddress = "213.187.0.1", Ping = 78, Load = 42, IsPremium = false },

                // Bangladesh
                new VPNServer { Id = "bd-dhaka", Name = "Bangladesh", Country = "BD", City = "Dhaka", Flag = "🇧🇩", Region = "Asia", IPAddress = "203.112.0.1", Ping = 125, Load = 65, IsPremium = false },
                new VPNServer { Id = "bd-chittagong", Name = "Bangladesh (Chittagong)", Country = "BD", City = "Chittagong", Flag = "🇧🇩", Region = "Asia", IPAddress = "203.112.1.1", Ping = 128, Load = 58, IsPremium = false },

                // Bhutan
                new VPNServer { Id = "bt-thimphu", Name = "Bhutan", Country = "BT", City = "Thimphu", Flag = "🇧🇹", Region = "Asia", IPAddress = "202.144.0.1", Ping = 142, Load = 25, IsPremium = false },

                // Brunei
                new VPNServer { Id = "bn-bandar", Name = "Brunei", Country = "BN", City = "Bandar Seri Begawan", Flag = "🇧🇳", Region = "Asia", IPAddress = "202.160.0.1", Ping = 135, Load = 28, IsPremium = false },

                // Cambodia
                new VPNServer { Id = "kh-phnom", Name = "Cambodia", Country = "KH", City = "Phnom Penh", Flag = "🇰🇭", Region = "Asia", IPAddress = "203.144.0.1", Ping = 132, Load = 35, IsPremium = false },

                // China
                new VPNServer { Id = "cn-beijing", Name = "China", Country = "CN", City = "Beijing", Flag = "🇨🇳", Region = "Asia", IPAddress = "203.205.0.1", Ping = 85, Load = 78, IsPremium = true },
                new VPNServer { Id = "cn-shanghai", Name = "China (Shanghai)", Country = "CN", City = "Shanghai", Flag = "🇨🇳", Region = "Asia", IPAddress = "203.205.1.1", Ping = 82, Load = 85, IsPremium = true },
                new VPNServer { Id = "cn-shenzhen", Name = "China (Shenzhen)", Country = "CN", City = "Shenzhen", Flag = "🇨🇳", Region = "Asia", IPAddress = "203.205.2.1", Ping = 88, Load = 72, IsPremium = true },
                new VPNServer { Id = "cn-hongkong", Name = "China (Hong Kong)", Country = "HK", City = "Hong Kong", Flag = "🇭🇰", Region = "Asia", IPAddress = "203.198.0.1", Ping = 75, Load = 65, IsPremium = true },

                // Georgia
                new VPNServer { Id = "ge-tbilisi", Name = "Georgia", Country = "GE", City = "Tbilisi", Flag = "🇬🇪", Region = "Asia", IPAddress = "31.146.0.1", Ping = 92, Load = 32, IsPremium = false },

                // India
                new VPNServer { Id = "in-mumbai", Name = "India", Country = "IN", City = "Mumbai", Flag = "🇮🇳", Region = "Asia", IPAddress = "203.122.0.1", Ping = 95, Load = 72, IsPremium = true },
                new VPNServer { Id = "in-delhi", Name = "India (Delhi)", Country = "IN", City = "Delhi", Flag = "🇮🇳", Region = "Asia", IPAddress = "203.122.1.1", Ping = 88, Load = 68, IsPremium = true },
                new VPNServer { Id = "in-bangalore", Name = "India (Bangalore)", Country = "IN", City = "Bangalore", Flag = "🇮🇳", Region = "Asia", IPAddress = "203.122.2.1", Ping = 92, Load = 58, IsPremium = true },

                // Indonesia
                new VPNServer { Id = "id-jakarta", Name = "Indonesia", Country = "ID", City = "Jakarta", Flag = "🇮🇩", Region = "Asia", IPAddress = "203.130.0.1", Ping = 125, Load = 55, IsPremium = false },
                new VPNServer { Id = "id-surabaya", Name = "Indonesia (Surabaya)", Country = "ID", City = "Surabaya", Flag = "🇮🇩", Region = "Asia", IPAddress = "203.130.1.1", Ping = 128, Load = 48, IsPremium = false },

                // Iran
                new VPNServer { Id = "ir-tehran", Name = "Iran", Country = "IR", City = "Tehran", Flag = "🇮🇷", Region = "Asia", IPAddress = "217.218.0.1", Ping = 105, Load = 45, IsPremium = false },
                new VPNServer { Id = "ir-isfahan", Name = "Iran (Isfahan)", Country = "IR", City = "Isfahan", Flag = "🇮🇷", Region = "Asia", IPAddress = "217.218.1.1", Ping = 108, Load = 38, IsPremium = false },

                // Iraq
                new VPNServer { Id = "iq-baghdad", Name = "Iraq", Country = "IQ", City = "Baghdad", Flag = "🇮🇶", Region = "Asia", IPAddress = "37.130.0.1", Ping = 98, Load = 42, IsPremium = false },

                // Israel
                new VPNServer { Id = "il-telaviv", Name = "Israel", Country = "IL", City = "Tel Aviv", Flag = "🇮🇱", Region = "Asia", IPAddress = "84.94.0.1", Ping = 68, Load = 48, IsPremium = true },

                // Japan
                new VPNServer { Id = "jp-tokyo", Name = "Japan", Country = "JP", City = "Tokyo", Flag = "🇯🇵", Region = "Asia", IPAddress = "203.138.0.1", Ping = 42, Load = 55, IsPremium = true },
                new VPNServer { Id = "jp-osaka", Name = "Japan (Osaka)", Country = "JP", City = "Osaka", Flag = "🇯🇵", Region = "Asia", IPAddress = "203.138.1.1", Ping = 45, Load = 48, IsPremium = true },

                // Jordan
                new VPNServer { Id = "jo-amman", Name = "Jordan", Country = "JO", City = "Amman", Flag = "🇯🇴", Region = "Asia", IPAddress = "81.10.0.1", Ping = 78, Load = 35, IsPremium = false },

                // Kazakhstan
                new VPNServer { Id = "kz-almaty", Name = "Kazakhstan", Country = "KZ", City = "Almaty", Flag = "🇰🇿", Region = "Asia", IPAddress = "2.72.0.1", Ping = 95, Load = 38, IsPremium = false },
                new VPNServer { Id = "kz-nur", Name = "Kazakhstan (Nur-Sultan)", Country = "KZ", City = "Nur-Sultan", Flag = "🇰🇿", Region = "Asia", IPAddress = "2.72.1.1", Ping = 92, Load = 32, IsPremium = false },

                // Kuwait
                new VPNServer { Id = "kw-kuwait", Name = "Kuwait", Country = "KW", City = "Kuwait City", Flag = "🇰🇼", Region = "Asia", IPAddress = "168.187.0.1", Ping = 75, Load = 42, IsPremium = false },

                // Kyrgyzstan
                new VPNServer { Id = "kg-bishkek", Name = "Kyrgyzstan", Country = "KG", City = "Bishkek", Flag = "🇰🇬", Region = "Asia", IPAddress = "84.16.0.1", Ping = 112, Load = 28, IsPremium = false },

                // Laos
                new VPNServer { Id = "la-vientiane", Name = "Laos", Country = "LA", City = "Vientiane", Flag = "🇱🇦", Region = "Asia", IPAddress = "202.137.0.1", Ping = 138, Load = 25, IsPremium = false },

                // Lebanon
                new VPNServer { Id = "lb-beirut", Name = "Lebanon", Country = "LB", City = "Beirut", Flag = "🇱🇧", Region = "Asia", IPAddress = "178.135.0.1", Ping = 72, Load = 45, IsPremium = false },

                // Malaysia
                new VPNServer { Id = "my-kualalumpur", Name = "Malaysia", Country = "MY", City = "Kuala Lumpur", Flag = "🇲🇾", Region = "Asia", IPAddress = "202.188.0.1", Ping = 118, Load = 52, IsPremium = false },
                new VPNServer { Id = "my-singapore", Name = "Singapore", Country = "SG", City = "Singapore", Flag = "🇸🇬", Region = "Asia", IPAddress = "203.211.0.1", Ping = 35, Load = 48, IsPremium = true },

                // Maldives
                new VPNServer { Id = "mv-male", Name = "Maldives", Country = "MV", City = "Malé", Flag = "🇲🇻", Region = "Asia", IPAddress = "202.1.0.1", Ping = 155, Load = 22, IsPremium = false },

                // Mongolia
                new VPNServer { Id = "mn-ulaanbaatar", Name = "Mongolia", Country = "MN", City = "Ulaanbaatar", Flag = "🇲🇳", Region = "Asia", IPAddress = "43.231.0.1", Ping = 125, Load = 32, IsPremium = false },

                // Myanmar
                new VPNServer { Id = "mm-yangon", Name = "Myanmar", Country = "MM", City = "Yangon", Flag = "🇲🇲", Region = "Asia", IPAddress = "203.81.0.1", Ping = 135, Load = 35, IsPremium = false },

                // Nepal
                new VPNServer { Id = "np-kathmandu", Name = "Nepal", Country = "NP", City = "Kathmandu", Flag = "🇳🇵", Region = "Asia", IPAddress = "202.52.0.1", Ping = 132, Load = 38, IsPremium = false },

                // North Korea
                new VPNServer { Id = "kp-pyongyang", Name = "North Korea", Country = "KP", City = "Pyongyang", Flag = "🇰🇵", Region = "Asia", IPAddress = "175.45.0.1", Ping = 145, Load = 15, IsPremium = false },

                // Oman
                new VPNServer { Id = "om-muscat", Name = "Oman", Country = "OM", City = "Muscat", Flag = "🇴🇲", Region = "Asia", IPAddress = "168.187.0.1", Ping = 82, Load = 32, IsPremium = false },

                // Pakistan
                new VPNServer { Id = "pk-islamabad", Name = "Pakistan", Country = "PK", City = "Islamabad", Flag = "🇵🇰", Region = "Asia", IPAddress = "203.135.0.1", Ping = 95, Load = 55, IsPremium = false },
                new VPNServer { Id = "pk-karachi", Name = "Pakistan (Karachi)", Country = "PK", City = "Karachi", Flag = "🇵🇰", Region = "Asia", IPAddress = "203.135.1.1", Ping = 88, Load = 48, IsPremium = false },

                // Palestine
                new VPNServer { Id = "ps-gaza", Name = "Palestine", Country = "PS", City = "Gaza", Flag = "🇵🇸", Region = "Asia", IPAddress = "213.244.0.1", Ping = 85, Load = 28, IsPremium = false },

                // Philippines
                new VPNServer { Id = "ph-manila", Name = "Philippines", Country = "PH", City = "Manila", Flag = "🇵🇭", Region = "Asia", IPAddress = "203.177.0.1", Ping = 115, Load = 52, IsPremium = false },

                // Qatar
                new VPNServer { Id = "qa-doha", Name = "Qatar", Country = "QA", City = "Doha", Flag = "🇶🇦", Region = "Asia", IPAddress = "178.153.0.1", Ping = 75, Load = 38, IsPremium = false },

                // Saudi Arabia
                new VPNServer { Id = "sa-riyadh", Name = "Saudi Arabia", Country = "SA", City = "Riyadh", Flag = "🇸🇦", Region = "Asia", IPAddress = "212.26.0.1", Ping = 78, Load = 45, IsPremium = false },
                new VPNServer { Id = "sa-jeddah", Name = "Saudi Arabia (Jeddah)", Country = "SA", City = "Jeddah", Flag = "🇸🇦", Region = "Asia", IPAddress = "212.26.1.1", Ping = 75, Load = 42, IsPremium = false },

                // South Korea
                new VPNServer { Id = "kr-seoul", Name = "South Korea", Country = "KR", City = "Seoul", Flag = "🇰🇷", Region = "Asia", IPAddress = "203.248.0.1", Ping = 55, Load = 58, IsPremium = true },
                new VPNServer { Id = "kr-busanjin", Name = "South Korea (Busan)", Country = "KR", City = "Busan", Flag = "🇰🇷", Region = "Asia", IPAddress = "203.248.1.1", Ping = 58, Load = 52, IsPremium = true },

                // Sri Lanka
                new VPNServer { Id = "lk-colombo", Name = "Sri Lanka", Country = "LK", City = "Colombo", Flag = "🇱🇰", Region = "Asia", IPAddress = "203.143.0.1", Ping = 128, Load = 38, IsPremium = false },

                // Syria
                new VPNServer { Id = "sy-damascus", Name = "Syria", Country = "SY", City = "Damascus", Flag = "🇸🇾", Region = "Asia", IPAddress = "5.0.0.1", Ping = 95, Load = 25, IsPremium = false },

                // Taiwan
                new VPNServer { Id = "tw-taipei", Name = "Taiwan", Country = "TW", City = "Taipei", Flag = "🇹🇼", Region = "Asia", IPAddress = "203.160.0.1", Ping = 68, Load = 45, IsPremium = false },

                // Tajikistan
                new VPNServer { Id = "tj-dushanbe", Name = "Tajikistan", Country = "TJ", City = "Dushanbe", Flag = "🇹🇯", Region = "Asia", IPAddress = "85.9.0.1", Ping = 118, Load = 22, IsPremium = false },

                // Thailand
                new VPNServer { Id = "th-bangkok", Name = "Thailand", Country = "TH", City = "Bangkok", Flag = "🇹🇭", Region = "Asia", IPAddress = "203.144.0.1", Ping = 105, Load = 48, IsPremium = false },
                new VPNServer { Id = "th-pattaya", Name = "Thailand (Pattaya)", Country = "TH", City = "Pattaya", Flag = "🇹🇭", Region = "Asia", IPAddress = "203.144.1.1", Ping = 108, Load = 42, IsPremium = false },

                // Timor-Leste
                new VPNServer { Id = "tl-dili", Name = "Timor-Leste", Country = "TL", City = "Dili", Flag = "🇹🇱", Region = "Asia", IPAddress = "202.65.0.1", Ping = 142, Load = 18, IsPremium = false },

                // Turkey
                new VPNServer { Id = "tr-istanbul", Name = "Turkey", Country = "TR", City = "Istanbul", Flag = "🇹🇷", Region = "Asia", IPAddress = "212.156.0.1", Ping = 65, Load = 52, IsPremium = true },
                new VPNServer { Id = "tr-ankara", Name = "Turkey (Ankara)", Country = "TR", City = "Ankara", Flag = "🇹🇷", Region = "Asia", IPAddress = "212.156.1.1", Ping = 68, Load = 45, IsPremium = true },

                // Turkmenistan
                new VPNServer { Id = "tm-ashgabat", Name = "Turkmenistan", Country = "TM", City = "Ashgabat", Flag = "🇹🇲", Region = "Asia", IPAddress = "95.85.0.1", Ping = 112, Load = 25, IsPremium = false },

                // United Arab Emirates
                new VPNServer { Id = "ae-dubai", Name = "UAE", Country = "AE", City = "Dubai", Flag = "🇦🇪", Region = "Asia", IPAddress = "94.200.0.1", Ping = 72, Load = 55, IsPremium = true },
                new VPNServer { Id = "ae-abudhabi", Name = "UAE (Abu Dhabi)", Country = "AE", City = "Abu Dhabi", Flag = "🇦🇪", Region = "Asia", IPAddress = "94.200.1.1", Ping = 75, Load = 48, IsPremium = true },

                // Uzbekistan
                new VPNServer { Id = "uz-tashkent", Name = "Uzbekistan", Country = "UZ", City = "Tashkent", Flag = "🇺🇿", Region = "Asia", IPAddress = "84.54.0.1", Ping = 105, Load = 35, IsPremium = false },

                // Vietnam
                new VPNServer { Id = "vn-hanoi", Name = "Vietnam", Country = "VN", City = "Hanoi", Flag = "🇻🇳", Region = "Asia", IPAddress = "203.113.0.1", Ping = 115, Load = 42, IsPremium = false },
                new VPNServer { Id = "vn-hochiminh", Name = "Vietnam (Ho Chi Minh)", Country = "VN", City = "Ho Chi Minh", Flag = "🇻🇳", Region = "Asia", IPAddress = "203.113.1.1", Ping = 118, Load = 38, IsPremium = false },

                // Yemen
                new VPNServer { Id = "ye-sanaa", Name = "Yemen", Country = "YE", City = "Sana'a", Flag = "🇾🇪", Region = "Asia", IPAddress = "134.35.0.1", Ping = 125, Load = 22, IsPremium = false },

                // EUROPE - Complete European Server Coverage
                // Albania
                new VPNServer { Id = "al-tirana", Name = "Albania", Country = "AL", City = "Tirana", Flag = "🇦🇱", Region = "Europe", IPAddress = "31.171.0.1", Ping = 75, Load = 32, IsPremium = false },

                // Andorra
                new VPNServer { Id = "ad-andorra", Name = "Andorra", Country = "AD", City = "Andorra la Vella", Flag = "🇦🇩", Region = "Europe", IPAddress = "194.158.0.1", Ping = 68, Load = 18, IsPremium = false },

                // Austria
                new VPNServer { Id = "at-vienna", Name = "Austria", Country = "AT", City = "Vienna", Flag = "🇦🇹", Region = "Europe", IPAddress = "78.104.0.1", Ping = 45, Load = 42, IsPremium = true },

                // Belarus
                new VPNServer { Id = "by-minsk", Name = "Belarus", Country = "BY", City = "Minsk", Flag = "🇧🇾", Region = "Europe", IPAddress = "37.17.0.1", Ping = 65, Load = 38, IsPremium = false },

                // Belgium
                new VPNServer { Id = "be-brussels", Name = "Belgium", Country = "BE", City = "Brussels", Flag = "🇧🇪", Region = "Europe", IPAddress = "81.246.0.1", Ping = 35, Load = 45, IsPremium = true },

                // Bosnia and Herzegovina
                new VPNServer { Id = "ba-sarajevo", Name = "Bosnia and Herzegovina", Country = "BA", City = "Sarajevo", Flag = "🇧🇦", Region = "Europe", IPAddress = "195.222.0.1", Ping = 55, Load = 28, IsPremium = false },

                // Bulgaria
                new VPNServer { Id = "bg-sofia", Name = "Bulgaria", Country = "BG", City = "Sofia", Flag = "🇧🇬", Region = "Europe", IPAddress = "87.121.0.1", Ping = 58, Load = 35, IsPremium = false },

                // Croatia
                new VPNServer { Id = "hr-zagreb", Name = "Croatia", Country = "HR", City = "Zagreb", Flag = "🇭🇷", Region = "Europe", IPAddress = "89.201.0.1", Ping = 48, Load = 38, IsPremium = false },

                // Cyprus
                new VPNServer { Id = "cy-nicosia", Name = "Cyprus", Country = "CY", City = "Nicosia", Flag = "🇨🇾", Region = "Europe", IPAddress = "213.7.0.1", Ping = 72, Load = 32, IsPremium = false },

                // Czechia
                new VPNServer { Id = "cz-prague", Name = "Czechia", Country = "CZ", City = "Prague", Flag = "🇨🇿", Region = "Europe", IPAddress = "81.31.0.1", Ping = 42, Load = 38, IsPremium = true },

                // Denmark
                new VPNServer { Id = "dk-copenhagen", Name = "Denmark", Country = "DK", City = "Copenhagen", Flag = "🇩🇰", Region = "Europe", IPAddress = "87.54.0.1", Ping = 38, Load = 42, IsPremium = true },

                // Estonia
                new VPNServer { Id = "ee-tallinn", Name = "Estonia", Country = "EE", City = "Tallinn", Flag = "🇪🇪", Region = "Europe", IPAddress = "194.126.0.1", Ping = 52, Load = 35, IsPremium = false },

                // Finland
                new VPNServer { Id = "fi-helsinki", Name = "Finland", Country = "FI", City = "Helsinki", Flag = "🇫🇮", Region = "Europe", IPAddress = "84.34.0.1", Ping = 45, Load = 38, IsPremium = true },

                // France
                new VPNServer { Id = "fr-paris", Name = "France", Country = "FR", City = "Paris", Flag = "🇫🇷", Region = "Europe", IPAddress = "194.2.0.1", Ping = 28, Load = 48, IsPremium = true },
                new VPNServer { Id = "fr-marseille", Name = "France (Marseille)", Country = "FR", City = "Marseille", Flag = "🇫🇷", Region = "Europe", IPAddress = "194.2.1.1", Ping = 32, Load = 42, IsPremium = true },

                // Germany
                new VPNServer { Id = "de-frankfurt", Name = "Germany", Country = "DE", City = "Frankfurt", Flag = "🇩🇪", Region = "Europe", IPAddress = "212.227.0.1", Ping = 25, Load = 45, IsPremium = true },
                new VPNServer { Id = "de-berlin", Name = "Germany (Berlin)", Country = "DE", City = "Berlin", Flag = "🇩🇪", Region = "Europe", IPAddress = "212.227.1.1", Ping = 28, Load = 42, IsPremium = true },

                // Greece
                new VPNServer { Id = "gr-athens", Name = "Greece", Country = "GR", City = "Athens", Flag = "🇬🇷", Region = "Europe", IPAddress = "62.103.0.1", Ping = 58, Load = 38, IsPremium = false },

                // Hungary
                new VPNServer { Id = "hu-budapest", Name = "Hungary", Country = "HU", City = "Budapest", Flag = "🇭🇺", Region = "Europe", IPAddress = "87.229.0.1", Ping = 45, Load = 35, IsPremium = false },

                // Iceland
                new VPNServer { Id = "is-reykjavik", Name = "Iceland", Country = "IS", City = "Reykjavik", Flag = "🇮🇸", Region = "Europe", IPAddress = "82.221.0.1", Ping = 85, Load = 25, IsPremium = false },

                // Ireland
                new VPNServer { Id = "ie-dublin", Name = "Ireland", Country = "IE", City = "Dublin", Flag = "🇮🇪", Region = "Europe", IPAddress = "89.185.0.1", Ping = 32, Load = 38, IsPremium = true },

                // Italy
                new VPNServer { Id = "it-rome", Name = "Italy", Country = "IT", City = "Rome", Flag = "🇮🇹", Region = "Europe", IPAddress = "151.99.0.1", Ping = 42, Load = 45, IsPremium = true },
                new VPNServer { Id = "it-milan", Name = "Italy (Milan)", Country = "IT", City = "Milan", Flag = "🇮🇹", Region = "Europe", IPAddress = "151.99.1.1", Ping = 38, Load = 42, IsPremium = true },

                // Kosovo
                new VPNServer { Id = "xk-pristina", Name = "Kosovo", Country = "XK", City = "Pristina", Flag = "🇽🇰", Region = "Europe", IPAddress = "95.100.0.1", Ping = 68, Load = 28, IsPremium = false },

                // Latvia
                new VPNServer { Id = "lv-riga", Name = "Latvia", Country = "LV", City = "Riga", Flag = "🇱🇻", Region = "Europe", IPAddress = "159.148.0.1", Ping = 55, Load = 32, IsPremium = false },

                // Liechtenstein
                new VPNServer { Id = "li-vaduz", Name = "Liechtenstein", Country = "LI", City = "Vaduz", Flag = "🇱🇮", Region = "Europe", IPAddress = "82.117.0.1", Ping = 52, Load = 15, IsPremium = false },

                // Lithuania
                new VPNServer { Id = "lt-vilnius", Name = "Lithuania", Country = "LT", City = "Vilnius", Flag = "🇱🇹", Region = "Europe", IPAddress = "78.61.0.1", Ping = 48, Load = 35, IsPremium = false },

                // Luxembourg
                new VPNServer { Id = "lu-luxembourg", Name = "Luxembourg", Country = "LU", City = "Luxembourg", Flag = "🇱🇺", Region = "Europe", IPAddress = "158.64.0.1", Ping = 35, Load = 28, IsPremium = false },

                // Malta
                new VPNServer { Id = "mt-valletta", Name = "Malta", Country = "MT", City = "Valletta", Flag = "🇲🇹", Region = "Europe", IPAddress = "217.29.0.1", Ping = 72, Load = 25, IsPremium = false },

                // Moldova
                new VPNServer { Id = "md-chisinau", Name = "Moldova", Country = "MD", City = "Chișinău", Flag = "🇲🇩", Region = "Europe", IPAddress = "37.120.0.1", Ping = 58, Load = 32, IsPremium = false },

                // Monaco
                new VPNServer { Id = "mc-monaco", Name = "Monaco", Country = "MC", City = "Monaco", Flag = "🇲🇨", Region = "Europe", IPAddress = "88.209.0.1", Ping = 42, Load = 18, IsPremium = false },

                // Montenegro
                new VPNServer { Id = "me-podgorica", Name = "Montenegro", Country = "ME", City = "Podgorica", Flag = "🇲🇪", Region = "Europe", IPAddress = "195.66.0.1", Ping = 55, Load = 22, IsPremium = false },

                // Netherlands
                new VPNServer { Id = "nl-amsterdam", Name = "Netherlands", Country = "NL", City = "Amsterdam", Flag = "🇳🇱", Region = "Europe", IPAddress = "145.131.0.1", Ping = 22, Load = 38, IsPremium = true },

                // North Macedonia
                new VPNServer { Id = "mk-skopje", Name = "North Macedonia", Country = "MK", City = "Skopje", Flag = "🇲🇰", Region = "Europe", IPAddress = "195.26.0.1", Ping = 58, Load = 28, IsPremium = false },

                // Norway
                new VPNServer { Id = "no-oslo", Name = "Norway", Country = "NO", City = "Oslo", Flag = "🇳🇴", Region = "Europe", IPAddress = "84.208.0.1", Ping = 45, Load = 35, IsPremium = true },

                // Poland
                new VPNServer { Id = "pl-warsaw", Name = "Poland", Country = "PL", City = "Warsaw", Flag = "🇵🇱", Region = "Europe", IPAddress = "83.144.0.1", Ping = 42, Load = 42, IsPremium = false },
                new VPNServer { Id = "pl-krakow", Name = "Poland (Krakow)", Country = "PL", City = "Krakow", Flag = "🇵🇱", Region = "Europe", IPAddress = "83.144.1.1", Ping = 45, Load = 38, IsPremium = false },

                // Portugal
                new VPNServer { Id = "pt-lisbon", Name = "Portugal", Country = "PT", City = "Lisbon", Flag = "🇵🇹", Region = "Europe", IPAddress = "213.13.0.1", Ping = 42, Load = 38, IsPremium = false },

                // Romania
                new VPNServer { Id = "ro-bucharest", Name = "Romania", Country = "RO", City = "Bucharest", Flag = "🇷🇴", Region = "Europe", IPAddress = "86.126.0.1", Ping = 48, Load = 35, IsPremium = false },

                // Russia
                new VPNServer { Id = "ru-moscow", Name = "Russia", Country = "RU", City = "Moscow", Flag = "🇷🇺", Region = "Europe", IPAddress = "5.61.0.1", Ping = 65, Load = 55, IsPremium = false },
                new VPNServer { Id = "ru-saintpetersburg", Name = "Russia (Saint Petersburg)", Country = "RU", City = "Saint Petersburg", Flag = "🇷🇺", Region = "Europe", IPAddress = "5.61.1.1", Ping = 68, Load = 48, IsPremium = false },

                // San Marino
                new VPNServer { Id = "sm-sanmarino", Name = "San Marino", Country = "SM", City = "San Marino", Flag = "🇸🇲", Region = "Europe", IPAddress = "185.21.0.1", Ping = 55, Load = 12, IsPremium = false },

                // Serbia
                new VPNServer { Id = "rs-belgrade", Name = "Serbia", Country = "RS", City = "Belgrade", Flag = "🇷🇸", Region = "Europe", IPAddress = "93.87.0.1", Ping = 52, Load = 38, IsPremium = false },

                // Slovakia
                new VPNServer { Id = "sk-bratislava", Name = "Slovakia", Country = "SK", City = "Bratislava", Flag = "🇸🇰", Region = "Europe", IPAddress = "213.81.0.1", Ping = 45, Load = 32, IsPremium = false },

                // Slovenia
                new VPNServer { Id = "si-ljubljana", Name = "Slovenia", Country = "SI", City = "Ljubljana", Flag = "🇸🇮", Region = "Europe", IPAddress = "193.2.0.1", Ping = 48, Load = 28, IsPremium = false },

                // Spain
                new VPNServer { Id = "es-madrid", Name = "Spain", Country = "ES", City = "Madrid", Flag = "🇪🇸", Region = "Europe", IPAddress = "217.216.0.1", Ping = 38, Load = 45, IsPremium = true },
                new VPNServer { Id = "es-barcelona", Name = "Spain (Barcelona)", Country = "ES", City = "Barcelona", Flag = "🇪🇸", Region = "Europe", IPAddress = "217.216.1.1", Ping = 35, Load = 42, IsPremium = true },

                // Sweden
                new VPNServer { Id = "se-stockholm", Name = "Sweden", Country = "SE", City = "Stockholm", Flag = "🇸🇪", Region = "Europe", IPAddress = "193.180.0.1", Ping = 38, Load = 38, IsPremium = true },

                // Switzerland
                new VPNServer { Id = "ch-zurich", Name = "Switzerland", Country = "CH", City = "Zurich", Flag = "🇨🇭", Region = "Europe", IPAddress = "81.221.0.1", Ping = 32, Load = 35, IsPremium = true },

                // Ukraine
                new VPNServer { Id = "ua-kyiv", Name = "Ukraine", Country = "UA", City = "Kyiv", Flag = "🇺🇦", Region = "Europe", IPAddress = "91.198.0.1", Ping = 55, Load = 42, IsPremium = false },
                new VPNServer { Id = "ua-kharkiv", Name = "Ukraine (Kharkiv)", Country = "UA", City = "Kharkiv", Flag = "🇺🇦", Region = "Europe", IPAddress = "91.198.1.1", Ping = 58, Load = 38, IsPremium = false },

                // United Kingdom
                new VPNServer { Id = "gb-london", Name = "United Kingdom", Country = "GB", City = "London", Flag = "🇬🇧", Region = "Europe", IPAddress = "81.187.0.1", Ping = 18, Load = 48, IsPremium = true },
                new VPNServer { Id = "gb-manchester", Name = "United Kingdom (Manchester)", Country = "GB", City = "Manchester", Flag = "🇬🇧", Region = "Europe", IPAddress = "81.187.1.1", Ping = 22, Load = 42, IsPremium = true },

                // Vatican City
                new VPNServer { Id = "va-vatican", Name = "Vatican City", Country = "VA", City = "Vatican City", Flag = "🇻🇦", Region = "Europe", IPAddress = "212.77.0.1", Ping = 55, Load = 8, IsPremium = false },

                // NORTH AMERICA - Complete North American Server Coverage
                // Antigua and Barbuda
                new VPNServer { Id = "ag-stjohns", Name = "Antigua and Barbuda", Country = "AG", City = "St. John's", Flag = "🇦🇬", Region = "North America", IPAddress = "192.225.0.1", Ping = 95, Load = 15, IsPremium = false },

                // Bahamas
                new VPNServer { Id = "bs-nassau", Name = "Bahamas", Country = "BS", City = "Nassau", Flag = "🇧🇸", Region = "North America", IPAddress = "206.41.0.1", Ping = 85, Load = 22, IsPremium = false },

                // Barbados
                new VPNServer { Id = "bb-bridgetown", Name = "Barbados", Country = "BB", City = "Bridgetown", Flag = "🇧🇧", Region = "North America", IPAddress = "200.1.0.1", Ping = 92, Load = 18, IsPremium = false },

                // Belize
                new VPNServer { Id = "bz-belmopan", Name = "Belize", Country = "BZ", City = "Belmopan", Flag = "🇧🇿", Region = "North America", IPAddress = "200.16.0.1", Ping = 78, Load = 25, IsPremium = false },

                // Canada
                new VPNServer { Id = "ca-toronto", Name = "Canada", Country = "CA", City = "Toronto", Flag = "🇨🇦", Region = "North America", IPAddress = "207.35.0.1", Ping = 32, Load = 42, IsPremium = true },
                new VPNServer { Id = "ca-montreal", Name = "Canada (Montreal)", Country = "CA", City = "Montreal", Flag = "🇨🇦", Region = "North America", IPAddress = "207.35.1.1", Ping = 35, Load = 38, IsPremium = true },
                new VPNServer { Id = "ca-vancouver", Name = "Canada (Vancouver)", Country = "CA", City = "Vancouver", Flag = "🇨🇦", Region = "North America", IPAddress = "207.35.2.1", Ping = 45, Load = 35, IsPremium = true },

                // Costa Rica
                new VPNServer { Id = "cr-san", Name = "Costa Rica", Country = "CR", City = "San José", Flag = "🇨🇷", Region = "North America", IPAddress = "201.192.0.1", Ping = 88, Load = 32, IsPremium = false },

                // Cuba
                new VPNServer { Id = "cu-havana", Name = "Cuba", Country = "CU", City = "Havana", Flag = "🇨🇺", Region = "North America", IPAddress = "200.55.0.1", Ping = 85, Load = 28, IsPremium = false },

                // Dominica
                new VPNServer { Id = "dm-roseau", Name = "Dominica", Country = "DM", City = "Roseau", Flag = "🇩🇲", Region = "North America", IPAddress = "192.243.0.1", Ping = 92, Load = 12, IsPremium = false },

                // Dominican Republic
                new VPNServer { Id = "do-santodomingo", Name = "Dominican Republic", Country = "DO", City = "Santo Domingo", Flag = "🇩🇴", Region = "North America", IPAddress = "190.103.0.1", Ping = 75, Load = 35, IsPremium = false },

                // El Salvador
                new VPNServer { Id = "sv-san", Name = "El Salvador", Country = "SV", City = "San Salvador", Flag = "🇸🇻", Region = "North America", IPAddress = "168.243.0.1", Ping = 82, Load = 28, IsPremium = false },

                // Grenada
                new VPNServer { Id = "gd-stgeorges", Name = "Grenada", Country = "GD", City = "St. George's", Flag = "🇬🇩", Region = "North America", IPAddress = "199.48.0.1", Ping = 95, Load = 15, IsPremium = false },

                // Guatemala
                new VPNServer { Id = "gt-guatemala", Name = "Guatemala", Country = "GT", City = "Guatemala City", Flag = "🇬🇹", Region = "North America", IPAddress = "168.243.0.1", Ping = 78, Load = 35, IsPremium = false },

                // Haiti
                new VPNServer { Id = "ht-portau", Name = "Haiti", Country = "HT", City = "Port-au-Prince", Flag = "🇭🇹", Region = "North America", IPAddress = "200.115.0.1", Ping = 85, Load = 25, IsPremium = false },

                // Honduras
                new VPNServer { Id = "hn-tegucigalpa", Name = "Honduras", Country = "HN", City = "Tegucigalpa", Flag = "🇭🇳", Region = "North America", IPAddress = "190.11.0.1", Ping = 82, Load = 28, IsPremium = false },

                // Jamaica
                new VPNServer { Id = "jm-kingston", Name = "Jamaica", Country = "JM", City = "Kingston", Flag = "🇯🇲", Region = "North America", IPAddress = "192.251.0.1", Ping = 75, Load = 32, IsPremium = false },

                // Mexico
                new VPNServer { Id = "mx-mexico", Name = "Mexico", Country = "MX", City = "Mexico City", Flag = "🇲🇽", Region = "North America", IPAddress = "201.144.0.1", Ping = 45, Load = 48, IsPremium = false },
                new VPNServer { Id = "mx-guadalajara", Name = "Mexico (Guadalajara)", Country = "MX", City = "Guadalajara", Flag = "🇲🇽", Region = "North America", IPAddress = "201.144.1.1", Ping = 48, Load = 42, IsPremium = false },

                // Nicaragua
                new VPNServer { Id = "ni-managua", Name = "Nicaragua", Country = "NI", City = "Managua", Flag = "🇳🇮", Region = "North America", IPAddress = "186.1.0.1", Ping = 85, Load = 25, IsPremium = false },

                // Panama
                new VPNServer { Id = "pa-panama", Name = "Panama", Country = "PA", City = "Panama City", Flag = "🇵🇦", Region = "North America", IPAddress = "186.15.0.1", Ping = 75, Load = 35, IsPremium = false },

                // Saint Kitts and Nevis
                new VPNServer { Id = "kn-basseterre", Name = "Saint Kitts and Nevis", Country = "KN", City = "Basseterre", Flag = "🇰🇳", Region = "North America", IPAddress = "198.167.0.1", Ping = 88, Load = 12, IsPremium = false },

                // Saint Lucia
                new VPNServer { Id = "lc-castries", Name = "Saint Lucia", Country = "LC", City = "Castries", Flag = "🇱🇨", Region = "North America", IPAddress = "199.253.0.1", Ping = 92, Load = 15, IsPremium = false },

                // Saint Vincent and the Grenadines
                new VPNServer { Id = "vc-kingstown", Name = "Saint Vincent and the Grenadines", Country = "VC", City = "Kingstown", Flag = "🇻🇨", Region = "North America", IPAddress = "198.32.0.1", Ping = 95, Load = 12, IsPremium = false },

                // Trinidad and Tobago
                new VPNServer { Id = "tt-portofspain", Name = "Trinidad and Tobago", Country = "TT", City = "Port of Spain", Flag = "🇹🇹", Region = "North America", IPAddress = "196.3.0.1", Ping = 78, Load = 28, IsPremium = false },

                // United States
                new VPNServer { Id = "us-east", Name = "United States (East)", Country = "US", City = "New York", Flag = "🇺🇸", Region = "North America", IPAddress = "204.15.0.1", Ping = 25, Load = 52, IsPremium = true },
                new VPNServer { Id = "us-west", Name = "United States (West)", Country = "US", City = "Los Angeles", Flag = "🇺🇸", Region = "North America", IPAddress = "204.15.1.1", Ping = 45, Load = 48, IsPremium = true },
                new VPNServer { Id = "us-south", Name = "United States (South)", Country = "US", City = "Dallas", Flag = "🇺🇸", Region = "North America", IPAddress = "204.15.2.1", Ping = 35, Load = 45, IsPremium = true },
                new VPNServer { Id = "us-midwest", Name = "United States (Midwest)", Country = "US", City = "Chicago", Flag = "🇺🇸", Region = "North America", IPAddress = "204.15.3.1", Ping = 32, Load = 42, IsPremium = true },

                // SOUTH AMERICA - Complete South American Server Coverage
                // Argentina
                new VPNServer { Id = "ar-buenos", Name = "Argentina", Country = "AR", City = "Buenos Aires", Flag = "🇦🇷", Region = "South America", IPAddress = "200.51.0.1", Ping = 125, Load = 45, IsPremium = false },
                new VPNServer { Id = "ar-cordoba", Name = "Argentina (Córdoba)", Country = "AR", City = "Córdoba", Flag = "🇦🇷", Region = "South America", IPAddress = "200.51.1.1", Ping = 128, Load = 38, IsPremium = false },

                // Bolivia
                new VPNServer { Id = "bo-santa", Name = "Bolivia", Country = "BO", City = "Santa Cruz", Flag = "🇧🇴", Region = "South America", IPAddress = "200.87.0.1", Ping = 115, Load = 32, IsPremium = false },

                // Brazil
                new VPNServer { Id = "br-saopaulo", Name = "Brazil", Country = "BR", City = "São Paulo", Flag = "🇧🇷", Region = "South America", IPAddress = "200.160.0.1", Ping = 95, Load = 55, IsPremium = true },
                new VPNServer { Id = "br-rio", Name = "Brazil (Rio de Janeiro)", Country = "BR", City = "Rio de Janeiro", Flag = "🇧🇷", Region = "South America", IPAddress = "200.160.1.1", Ping = 92, Load = 52, IsPremium = true },
                new VPNServer { Id = "br-brasilia", Name = "Brazil (Brasília)", Country = "BR", City = "Brasília", Flag = "🇧🇷", Region = "South America", IPAddress = "200.160.2.1", Ping = 88, Load = 48, IsPremium = true },

                // Chile
                new VPNServer { Id = "cl-santiago", Name = "Chile", Country = "CL", City = "Santiago", Flag = "🇨🇱", Region = "South America", IPAddress = "200.75.0.1", Ping = 108, Load = 42, IsPremium = false },
                new VPNServer { Id = "cl-valparaiso", Name = "Chile (Valparaíso)", Country = "CL", City = "Valparaíso", Flag = "🇨🇱", Region = "South America", IPAddress = "200.75.1.1", Ping = 105, Load = 38, IsPremium = false },

                // Colombia
                new VPNServer { Id = "co-bogota", Name = "Colombia", Country = "CO", City = "Bogotá", Flag = "🇨🇴", Region = "South America", IPAddress = "200.13.0.1", Ping = 85, Load = 48, IsPremium = false },
                new VPNServer { Id = "co-medellin", Name = "Colombia (Medellín)", Country = "CO", City = "Medellín", Flag = "🇨🇴", Region = "South America", IPAddress = "200.13.1.1", Ping = 82, Load = 42, IsPremium = false },

                // Ecuador
                new VPNServer { Id = "ec-quito", Name = "Ecuador", Country = "EC", City = "Quito", Flag = "🇪🇨", Region = "South America", IPAddress = "186.46.0.1", Ping = 92, Load = 35, IsPremium = false },

                // Guyana
                new VPNServer { Id = "gy-georgetown", Name = "Guyana", Country = "GY", City = "Georgetown", Flag = "🇬🇾", Region = "South America", IPAddress = "200.21.0.1", Ping = 95, Load = 25, IsPremium = false },

                // Paraguay
                new VPNServer { Id = "py-asuncion", Name = "Paraguay", Country = "PY", City = "Asunción", Flag = "🇵🇾", Region = "South America", IPAddress = "200.85.0.1", Ping = 115, Load = 28, IsPremium = false },

                // Peru
                new VPNServer { Id = "pe-lima", Name = "Peru", Country = "PE", City = "Lima", Flag = "🇵🇪", Region = "South America", IPAddress = "200.48.0.1", Ping = 105, Load = 38, IsPremium = false },

                // Suriname
                new VPNServer { Id = "sr-paramaribo", Name = "Suriname", Country = "SR", City = "Paramaribo", Flag = "🇸🇷", Region = "South America", IPAddress = "186.179.0.1", Ping = 98, Load = 22, IsPremium = false },

                // Uruguay
                new VPNServer { Id = "uy-montevideo", Name = "Uruguay", Country = "UY", City = "Montevideo", Flag = "🇺🇾", Region = "South America", IPAddress = "167.56.0.1", Ping = 118, Load = 32, IsPremium = false },

                // Venezuela
                new VPNServer { Id = "ve-caracas", Name = "Venezuela", Country = "VE", City = "Caracas", Flag = "🇻🇪", Region = "South America", IPAddress = "200.35.0.1", Ping = 88, Load = 35, IsPremium = false },

                // OCEANIA - Complete Oceanian Server Coverage
                // Australia
                new VPNServer { Id = "au-sydney", Name = "Australia", Country = "AU", City = "Sydney", Flag = "🇦🇺", Region = "Oceania", IPAddress = "203.2.0.1", Ping = 185, Load = 45, IsPremium = true },
                new VPNServer { Id = "au-melbourne", Name = "Australia (Melbourne)", Country = "AU", City = "Melbourne", Flag = "🇦🇺", Region = "Oceania", IPAddress = "203.2.1.1", Ping = 188, Load = 42, IsPremium = true },
                new VPNServer { Id = "au-perth", Name = "Australia (Perth)", Country = "AU", City = "Perth", Flag = "🇦🇺", Region = "Oceania", IPAddress = "203.2.2.1", Ping = 192, Load = 38, IsPremium = true },

                // Fiji
                new VPNServer { Id = "fj-suva", Name = "Fiji", Country = "FJ", City = "Suva", Flag = "🇫🇯", Region = "Oceania", IPAddress = "202.137.0.1", Ping = 195, Load = 18, IsPremium = false },

                // Kiribati
                new VPNServer { Id = "ki-tarawa", Name = "Kiribati", Country = "KI", City = "Tarawa", Flag = "🇰🇮", Region = "Oceania", IPAddress = "192.154.0.1", Ping = 205, Load = 8, IsPremium = false },

                // Marshall Islands
                new VPNServer { Id = "mh-majuro", Name = "Marshall Islands", Country = "MH", City = "Majuro", Flag = "🇲🇭", Region = "Oceania", IPAddress = "202.0.0.1", Ping = 198, Load = 12, IsPremium = false },

                // Micronesia
                new VPNServer { Id = "fm-palikir", Name = "Micronesia", Country = "FM", City = "Palikir", Flag = "🇫🇲", Region = "Oceania", IPAddress = "202.0.0.1", Ping = 200, Load = 10, IsPremium = false },

                // Nauru
                new VPNServer { Id = "nr-yaren", Name = "Nauru", Country = "NR", City = "Yaren", Flag = "🇳🇷", Region = "Oceania", IPAddress = "203.161.0.1", Ping = 202, Load = 6, IsPremium = false },

                // New Zealand
                new VPNServer { Id = "nz-auckland", Name = "New Zealand", Country = "NZ", City = "Auckland", Flag = "🇳🇿", Region = "Oceania", IPAddress = "202.27.0.1", Ping = 178, Load = 35, IsPremium = false },
                new VPNServer { Id = "nz-wellington", Name = "New Zealand (Wellington)", Country = "NZ", City = "Wellington", Flag = "🇳🇿", Region = "Oceania", IPAddress = "202.27.1.1", Ping = 182, Load = 32, IsPremium = false },

                // Palau
                new VPNServer { Id = "pw-ngermelukl", Name = "Palau", Country = "PW", City = "Ngerulmud", Flag = "🇵🇼", Region = "Oceania", IPAddress = "198.187.0.1", Ping = 195, Load = 8, IsPremium = false },

                // Papua New Guinea
                new VPNServer { Id = "pg-portmoresby", Name = "Papua New Guinea", Country = "PG", City = "Port Moresby", Flag = "🇵🇬", Region = "Oceania", IPAddress = "202.1.0.1", Ping = 185, Load = 22, IsPremium = false },

                // Samoa
                new VPNServer { Id = "ws-apia", Name = "Samoa", Country = "WS", City = "Apia", Flag = "🇼🇸", Region = "Oceania", IPAddress = "202.2.0.1", Ping = 198, Load = 15, IsPremium = false },

                // Solomon Islands
                new VPNServer { Id = "sb-honiara", Name = "Solomon Islands", Country = "SB", City = "Honiara", Flag = "🇸🇧", Region = "Oceania", IPAddress = "202.14.0.1", Ping = 192, Load = 12, IsPremium = false },

                // Tonga
                new VPNServer { Id = "to-nukualofa", Name = "Tonga", Country = "TO", City = "Nuku'alofa", Flag = "🇹🇴", Region = "Oceania", IPAddress = "202.0.0.1", Ping = 200, Load = 10, IsPremium = false },

                // Tuvalu
                new VPNServer { Id = "tv-funafuti", Name = "Tuvalu", Country = "TV", City = "Funafuti", Flag = "🇹🇻", Region = "Oceania", IPAddress = "202.2.0.1", Ping = 205, Load = 5, IsPremium = false },

                // Vanuatu
                new VPNServer { Id = "vu-portvila", Name = "Vanuatu", Country = "VU", City = "Port Vila", Flag = "🇻🇺", Region = "Oceania", IPAddress = "202.80.0.1", Ping = 188, Load = 15, IsPremium = false },

                // Algeria - North Africa
                new VPNServer { Id = "dz-algiers", Name = "Algeria", Country = "DZ", City = "Algiers", Flag = "🇩🇿", Region = "North Africa", IPAddress = "197.205.0.1", Ping = 85, Load = 35, IsPremium = false },
                new VPNServer { Id = "dz-oran", Name = "Algeria (Oran)", Country = "DZ", City = "Oran", Flag = "🇩🇿", Region = "North Africa", IPAddress = "197.205.1.1", Ping = 82, Load = 28, IsPremium = false },
                new VPNServer { Id = "dz-constantine", Name = "Algeria (Constantine)", Country = "DZ", City = "Constantine", Flag = "🇩🇿", Region = "North Africa", IPAddress = "197.205.2.1", Ping = 88, Load = 42, IsPremium = false },

                // Angola - Southern Africa
                new VPNServer { Id = "ao-luanda", Name = "Angola", Country = "AO", City = "Luanda", Flag = "🇦🇴", Region = "Southern Africa", IPAddress = "197.216.0.1", Ping = 125, Load = 45, IsPremium = false },
                new VPNServer { Id = "ao-lubango", Name = "Angola (Lubango)", Country = "AO", City = "Lubango", Flag = "🇦🇴", Region = "Southern Africa", IPAddress = "197.216.1.1", Ping = 132, Load = 38, IsPremium = false },
                new VPNServer { Id = "ao-huambo", Name = "Angola (Huambo)", Country = "AO", City = "Huambo", Flag = "🇦🇴", Region = "Southern Africa", IPAddress = "197.216.2.1", Ping = 128, Load = 52, IsPremium = false },

                // Benin - West Africa
                new VPNServer { Id = "bj-cotonou", Name = "Benin", Country = "BJ", City = "Cotonou", Flag = "🇧🇯", Region = "West Africa", IPAddress = "197.234.0.1", Ping = 95, Load = 32, IsPremium = false },
                new VPNServer { Id = "bj-portonovo", Name = "Benin (Porto-Novo)", Country = "BJ", City = "Porto-Novo", Flag = "🇧🇯", Region = "West Africa", IPAddress = "197.234.1.1", Ping = 92, Load = 25, IsPremium = false },

                // Botswana - Southern Africa
                new VPNServer { Id = "bw-gaborone", Name = "Botswana", Country = "BW", City = "Gaborone", Flag = "🇧🇼", Region = "Southern Africa", IPAddress = "168.167.0.1", Ping = 145, Load = 28, IsPremium = false },
                new VPNServer { Id = "bw-francistown", Name = "Botswana (Francistown)", Country = "BW", City = "Francistown", Flag = "🇧🇼", Region = "Southern Africa", IPAddress = "168.167.1.1", Ping = 142, Load = 35, IsPremium = false },

                // Burkina Faso - West Africa
                new VPNServer { Id = "bf-ouagadougou", Name = "Burkina Faso", Country = "BF", City = "Ouagadougou", Flag = "🇧🇫", Region = "West Africa", IPAddress = "196.200.0.1", Ping = 88, Load = 41, IsPremium = false },
                new VPNServer { Id = "bf-bobo", Name = "Burkina Faso (Bobo-Dioulasso)", Country = "BF", City = "Bobo-Dioulasso", Flag = "🇧🇫", Region = "West Africa", IPAddress = "196.200.1.1", Ping = 85, Load = 29, IsPremium = false },

                // Burundi - East Africa
                new VPNServer { Id = "bi-bujumbura", Name = "Burundi", Country = "BI", City = "Bujumbura", Flag = "🇧🇮", Region = "East Africa", IPAddress = "196.12.0.1", Ping = 135, Load = 38, IsPremium = false },
                new VPNServer { Id = "bi-gitega", Name = "Burundi (Gitega)", Country = "BI", City = "Gitega", Flag = "🇧🇮", Region = "East Africa", IPAddress = "196.12.1.1", Ping = 138, Load = 25, IsPremium = false },

                // Cabo Verde - West Africa
                new VPNServer { Id = "cv-praia", Name = "Cabo Verde", Country = "CV", City = "Praia", Flag = "🇨🇻", Region = "West Africa", IPAddress = "197.214.0.1", Ping = 75, Load = 22, IsPremium = false },
                new VPNServer { Id = "cv-mindelo", Name = "Cabo Verde (Mindelo)", Country = "CV", City = "Mindelo", Flag = "🇨🇻", Region = "West Africa", IPAddress = "197.214.1.1", Ping = 78, Load = 18, IsPremium = false },

                // Cameroon - Central Africa
                new VPNServer { Id = "cm-yaounde", Name = "Cameroon", Country = "CM", City = "Yaoundé", Flag = "🇨🇲", Region = "Central Africa", IPAddress = "196.201.0.1", Ping = 105, Load = 45, IsPremium = false },
                new VPNServer { Id = "cm-douala", Name = "Cameroon (Douala)", Country = "CM", City = "Douala", Flag = "🇨🇲", Region = "Central Africa", IPAddress = "196.201.1.1", Ping = 102, Load = 38, IsPremium = false },
                new VPNServer { Id = "cm-garoua", Name = "Cameroon (Garoua)", Country = "CM", City = "Garoua", Flag = "🇨🇲", Region = "Central Africa", IPAddress = "196.201.2.1", Ping = 108, Load = 32, IsPremium = false },

                // Central African Republic - Central Africa
                new VPNServer { Id = "cf-bangui", Name = "Central African Republic", Country = "CF", City = "Bangui", Flag = "🇨🇫", Region = "Central Africa", IPAddress = "197.239.0.1", Ping = 115, Load = 28, IsPremium = false },
                new VPNServer { Id = "cf-bimbo", Name = "Central African Republic (Bimbo)", Country = "CF", City = "Bimbo", Flag = "🇨🇫", Region = "Central Africa", IPAddress = "197.239.1.1", Ping = 118, Load = 22, IsPremium = false },

                // Chad - Central Africa
                new VPNServer { Id = "td-ndjamena", Name = "Chad", Country = "TD", City = "N'Djamena", Flag = "🇹🇩", Region = "Central Africa", IPAddress = "197.241.0.1", Ping = 110, Load = 35, IsPremium = false },
                new VPNServer { Id = "td-moundou", Name = "Chad (Moundou)", Country = "TD", City = "Moundou", Flag = "🇹🇩", Region = "Central Africa", IPAddress = "197.241.1.1", Ping = 112, Load = 42, IsPremium = false },

                // Comoros - East Africa
                new VPNServer { Id = "km-moroni", Name = "Comoros", Country = "KM", City = "Moroni", Flag = "🇰🇲", Region = "East Africa", IPAddress = "197.255.0.1", Ping = 140, Load = 15, IsPremium = false },
                new VPNServer { Id = "km-mutsamudu", Name = "Comoros (Mutsamudu)", Country = "KM", City = "Mutsamudu", Flag = "🇰🇲", Region = "East Africa", IPAddress = "197.255.1.1", Ping = 142, Load = 12, IsPremium = false },

                // Congo Republic - Central Africa
                new VPNServer { Id = "cg-brazzaville", Name = "Congo Republic", Country = "CG", City = "Brazzaville", Flag = "🇨🇬", Region = "Central Africa", IPAddress = "197.248.0.1", Ping = 120, Load = 38, IsPremium = false },
                new VPNServer { Id = "cg-pointe", Name = "Congo Republic (Pointe-Noire)", Country = "CG", City = "Pointe-Noire", Flag = "🇨🇬", Region = "Central Africa", IPAddress = "197.248.1.1", Ping = 122, Load = 32, IsPremium = false },

                // Côte d'Ivoire - West Africa
                new VPNServer { Id = "ci-abidjan", Name = "Côte d'Ivoire", Country = "CI", City = "Abidjan", Flag = "🇨🇮", Region = "West Africa", IPAddress = "197.230.0.1", Ping = 90, Load = 42, IsPremium = false },
                new VPNServer { Id = "ci-yamoussoukro", Name = "Côte d'Ivoire (Yamoussoukro)", Country = "CI", City = "Yamoussoukro", Flag = "🇨🇮", Region = "West Africa", IPAddress = "197.230.1.1", Ping = 88, Load = 35, IsPremium = false },

                // Djibouti - East Africa
                new VPNServer { Id = "dj-djibouti", Name = "Djibouti", Country = "DJ", City = "Djibouti", Flag = "🇩🇯", Region = "East Africa", IPAddress = "197.241.0.1", Ping = 130, Load = 25, IsPremium = false },
                new VPNServer { Id = "dj-ali", Name = "Djibouti (Ali Sabieh)", Country = "DJ", City = "Ali Sabieh", Flag = "🇩🇯", Region = "East Africa", IPAddress = "197.241.1.1", Ping = 132, Load = 18, IsPremium = false },

                // DR Congo - Central Africa
                new VPNServer { Id = "cd-kinshasa", Name = "DR Congo", Country = "CD", City = "Kinshasa", Flag = "🇨🇩", Region = "Central Africa", IPAddress = "197.243.0.1", Ping = 125, Load = 48, IsPremium = false },
                new VPNServer { Id = "cd-lubumbashi", Name = "DR Congo (Lubumbashi)", Country = "CD", City = "Lubumbashi", Flag = "🇨🇩", Region = "Central Africa", IPAddress = "197.243.1.1", Ping = 128, Load = 42, IsPremium = false },
                new VPNServer { Id = "cd-goma", Name = "DR Congo (Goma)", Country = "CD", City = "Goma", Flag = "🇨🇩", Region = "Central Africa", IPAddress = "197.243.2.1", Ping = 132, Load = 35, IsPremium = false },

                // Egypt - North Africa
                new VPNServer { Id = "eg-cairo", Name = "Egypt", Country = "EG", City = "Cairo", Flag = "🇪🇬", Region = "North Africa", IPAddress = "197.32.0.1", Ping = 65, Load = 55, IsPremium = true },
                new VPNServer { Id = "eg-alexandria", Name = "Egypt (Alexandria)", Country = "EG", City = "Alexandria", Flag = "🇪🇬", Region = "North Africa", IPAddress = "197.32.1.1", Ping = 68, Load = 48, IsPremium = true },
                new VPNServer { Id = "eg-giza", Name = "Egypt (Giza)", Country = "EG", City = "Giza", Flag = "🇪🇬", Region = "North Africa", IPAddress = "197.32.2.1", Ping = 66, Load = 52, IsPremium = true },

                // Equatorial Guinea - Central Africa
                new VPNServer { Id = "gq-malabo", Name = "Equatorial Guinea", Country = "GQ", City = "Malabo", Flag = "🇬🇶", Region = "Central Africa", IPAddress = "197.255.0.1", Ping = 110, Load = 22, IsPremium = false },
                new VPNServer { Id = "gq-bata", Name = "Equatorial Guinea (Bata)", Country = "GQ", City = "Bata", Flag = "🇬🇶", Region = "Central Africa", IPAddress = "197.255.1.1", Ping = 108, Load = 18, IsPremium = false },

                // Eritrea - East Africa
                new VPNServer { Id = "er-asmara", Name = "Eritrea", Country = "ER", City = "Asmara", Flag = "🇪🇷", Region = "East Africa", IPAddress = "196.200.0.1", Ping = 135, Load = 15, IsPremium = false },
                new VPNServer { Id = "er-keren", Name = "Eritrea (Keren)", Country = "ER", City = "Keren", Flag = "🇪🇷", Region = "East Africa", IPAddress = "196.200.1.1", Ping = 138, Load = 12, IsPremium = false },

                // Eswatini - Southern Africa
                new VPNServer { Id = "sz-mbabane", Name = "Eswatini", Country = "SZ", City = "Mbabane", Flag = "🇸🇿", Region = "Southern Africa", IPAddress = "196.43.0.1", Ping = 155, Load = 25, IsPremium = false },
                new VPNServer { Id = "sz-manzini", Name = "Eswatini (Manzini)", Country = "SZ", City = "Manzini", Flag = "🇸🇿", Region = "Southern Africa", IPAddress = "196.43.1.1", Ping = 158, Load = 22, IsPremium = false },

                // Ethiopia - East Africa
                new VPNServer { Id = "et-addis", Name = "Ethiopia", Country = "ET", City = "Addis Ababa", Flag = "🇪🇹", Region = "East Africa", IPAddress = "196.188.0.1", Ping = 120, Load = 45, IsPremium = false },
                new VPNServer { Id = "et-dire", Name = "Ethiopia (Dire Dawa)", Country = "ET", City = "Dire Dawa", Flag = "🇪🇹", Region = "East Africa", IPAddress = "196.188.1.1", Ping = 118, Load = 38, IsPremium = false },
                new VPNServer { Id = "et-mekelle", Name = "Ethiopia (Mekelle)", Country = "ET", City = "Mekelle", Flag = "🇪🇹", Region = "East Africa", IPAddress = "196.188.2.1", Ping = 122, Load = 32, IsPremium = false },

                // Gabon - Central Africa
                new VPNServer { Id = "ga-libreville", Name = "Gabon", Country = "GA", City = "Libreville", Flag = "🇬🇦", Region = "Central Africa", IPAddress = "197.255.0.1", Ping = 115, Load = 28, IsPremium = false },
                new VPNServer { Id = "ga-port", Name = "Gabon (Port-Gentil)", Country = "GA", City = "Port-Gentil", Flag = "🇬🇦", Region = "Central Africa", IPAddress = "197.255.1.1", Ping = 118, Load = 25, IsPremium = false },

                // Gambia - West Africa
                new VPNServer { Id = "gm-banjul", Name = "Gambia", Country = "GM", City = "Banjul", Flag = "🇬🇲", Region = "West Africa", IPAddress = "197.255.0.1", Ping = 78, Load = 22, IsPremium = false },
                new VPNServer { Id = "gm-serrekunda", Name = "Gambia (Serrekunda)", Country = "GM", City = "Serrekunda", Flag = "🇬🇲", Region = "West Africa", IPAddress = "197.255.1.1", Ping = 75, Load = 18, IsPremium = false },

                // Ghana - West Africa
                new VPNServer { Id = "gh-accra", Name = "Ghana", Country = "GH", City = "Accra", Flag = "🇬🇭", Region = "West Africa", IPAddress = "197.251.0.1", Ping = 92, Load = 48, IsPremium = false },
                new VPNServer { Id = "gh-kumasi", Name = "Ghana (Kumasi)", Country = "GH", City = "Kumasi", Flag = "🇬🇭", Region = "West Africa", IPAddress = "197.251.1.1", Ping = 88, Load = 42, IsPremium = false },
                new VPNServer { Id = "gh-takoradi", Name = "Ghana (Takoradi)", Country = "GH", City = "Takoradi", Flag = "🇬🇭", Region = "West Africa", IPAddress = "197.251.2.1", Ping = 85, Load = 35, IsPremium = false },

                // Guinea - West Africa
                new VPNServer { Id = "gn-conakry", Name = "Guinea", Country = "GN", City = "Conakry", Flag = "🇬🇳", Region = "West Africa", IPAddress = "197.149.0.1", Ping = 95, Load = 32, IsPremium = false },
                new VPNServer { Id = "gn-kankan", Name = "Guinea (Kankan)", Country = "GN", City = "Kankan", Flag = "🇬🇳", Region = "West Africa", IPAddress = "197.149.1.1", Ping = 98, Load = 25, IsPremium = false },

                // Guinea-Bissau - West Africa
                new VPNServer { Id = "gw-bissau", Name = "Guinea-Bissau", Country = "GW", City = "Bissau", Flag = "🇬🇼", Region = "West Africa", IPAddress = "197.214.0.1", Ping = 82, Load = 18, IsPremium = false },
                new VPNServer { Id = "gw-bafata", Name = "Guinea-Bissau (Bafatá)", Country = "GW", City = "Bafatá", Flag = "🇬🇼", Region = "West Africa", IPAddress = "197.214.1.1", Ping = 85, Load = 15, IsPremium = false },

                // Kenya - East Africa
                new VPNServer { Id = "ke-nairobi", Name = "Kenya", Country = "KE", City = "Nairobi", Flag = "🇰🇪", Region = "East Africa", IPAddress = "197.248.0.1", Ping = 110, Load = 52, IsPremium = true },
                new VPNServer { Id = "ke-mombasa", Name = "Kenya (Mombasa)", Country = "KE", City = "Mombasa", Flag = "🇰🇪", Region = "East Africa", IPAddress = "197.248.1.1", Ping = 108, Load = 45, IsPremium = true },
                new VPNServer { Id = "ke-nakuru", Name = "Kenya (Nakuru)", Country = "KE", City = "Nakuru", Flag = "🇰🇪", Region = "East Africa", IPAddress = "197.248.2.1", Ping = 105, Load = 38, IsPremium = true },

                // Lesotho - Southern Africa
                new VPNServer { Id = "ls-maseru", Name = "Lesotho", Country = "LS", City = "Maseru", Flag = "🇱🇸", Region = "Southern Africa", IPAddress = "196.43.0.1", Ping = 148, Load = 22, IsPremium = false },
                new VPNServer { Id = "ls-mafeteng", Name = "Lesotho (Mafeteng)", Country = "LS", City = "Mafeteng", Flag = "🇱🇸", Region = "Southern Africa", IPAddress = "196.43.1.1", Ping = 145, Load = 18, IsPremium = false },

                // Liberia - West Africa
                new VPNServer { Id = "lr-monrovia", Name = "Liberia", Country = "LR", City = "Monrovia", Flag = "🇱🇷", Region = "West Africa", IPAddress = "197.231.0.1", Ping = 98, Load = 28, IsPremium = false },
                new VPNServer { Id = "lr-gbarnga", Name = "Liberia (Gbarnga)", Country = "LR", City = "Gbarnga", Flag = "🇱🇷", Region = "West Africa", IPAddress = "197.231.1.1", Ping = 95, Load = 25, IsPremium = false },

                // Libya - North Africa
                new VPNServer { Id = "ly-tripoli", Name = "Libya", Country = "LY", City = "Tripoli", Flag = "🇱🇾", Region = "North Africa", IPAddress = "197.252.0.1", Ping = 75, Load = 35, IsPremium = false },
                new VPNServer { Id = "ly-benghazi", Name = "Libya (Benghazi)", Country = "LY", City = "Benghazi", Flag = "🇱🇾", Region = "North Africa", IPAddress = "197.252.1.1", Ping = 78, Load = 42, IsPremium = false },
                new VPNServer { Id = "ly-misrata", Name = "Libya (Misrata)", Country = "LY", City = "Misrata", Flag = "🇱🇾", Region = "North Africa", IPAddress = "197.252.2.1", Ping = 72, Load = 38, IsPremium = false },

                // Madagascar - East Africa
                new VPNServer { Id = "mg-antananarivo", Name = "Madagascar", Country = "MG", City = "Antananarivo", Flag = "🇲🇬", Region = "East Africa", IPAddress = "197.255.0.1", Ping = 145, Load = 32, IsPremium = false },
                new VPNServer { Id = "mg-toamasina", Name = "Madagascar (Toamasina)", Country = "MG", City = "Toamasina", Flag = "🇲🇬", Region = "East Africa", IPAddress = "197.255.1.1", Ping = 148, Load = 28, IsPremium = false },

                // Malawi - Southern Africa
                new VPNServer { Id = "mw-lilongwe", Name = "Malawi", Country = "MW", City = "Lilongwe", Flag = "🇲🇼", Region = "Southern Africa", IPAddress = "196.46.0.1", Ping = 138, Load = 35, IsPremium = false },
                new VPNServer { Id = "mw-blantyre", Name = "Malawi (Blantyre)", Country = "MW", City = "Blantyre", Flag = "🇲🇼", Region = "Southern Africa", IPAddress = "196.46.1.1", Ping = 135, Load = 42, IsPremium = false },

                // Mali - West Africa
                new VPNServer { Id = "ml-bamako", Name = "Mali", Country = "ML", City = "Bamako", Flag = "🇲🇱", Region = "West Africa", IPAddress = "197.230.0.1", Ping = 88, Load = 38, IsPremium = false },
                new VPNServer { Id = "ml-sikasso", Name = "Mali (Sikasso)", Country = "ML", City = "Sikasso", Flag = "🇲🇱", Region = "West Africa", IPAddress = "197.230.1.1", Ping = 85, Load = 32, IsPremium = false },

                // Mauritania - West Africa
                new VPNServer { Id = "mr-nouakchott", Name = "Mauritania", Country = "MR", City = "Nouakchott", Flag = "🇲🇷", Region = "West Africa", IPAddress = "197.255.0.1", Ping = 80, Load = 25, IsPremium = false },
                new VPNServer { Id = "mr-nouadhibou", Name = "Mauritania (Nouadhibou)", Country = "MR", City = "Nouadhibou", Flag = "🇲🇷", Region = "West Africa", IPAddress = "197.255.1.1", Ping = 82, Load = 22, IsPremium = false },

                // Mauritius - East Africa
                new VPNServer { Id = "mu-portlouis", Name = "Mauritius", Country = "MU", City = "Port Louis", Flag = "🇲🇺", Region = "East Africa", IPAddress = "197.255.0.1", Ping = 155, Load = 28, IsPremium = false },
                new VPNServer { Id = "mu-curepipe", Name = "Mauritius (Curepipe)", Country = "MU", City = "Curepipe", Flag = "🇲🇺", Region = "East Africa", IPAddress = "197.255.1.1", Ping = 158, Load = 25, IsPremium = false },

                // Morocco - North Africa
                new VPNServer { Id = "ma-rabat", Name = "Morocco", Country = "MA", City = "Rabat", Flag = "🇲🇦", Region = "North Africa", IPAddress = "197.230.0.1", Ping = 70, Load = 42, IsPremium = true },
                new VPNServer { Id = "ma-casablanca", Name = "Morocco (Casablanca)", Country = "MA", City = "Casablanca", Flag = "🇲🇦", Region = "North Africa", IPAddress = "197.230.1.1", Ping = 68, Load = 48, IsPremium = true },
                new VPNServer { Id = "ma-marrakech", Name = "Morocco (Marrakech)", Country = "MA", City = "Marrakech", Flag = "🇲🇦", Region = "North Africa", IPAddress = "197.230.2.1", Ping = 72, Load = 35, IsPremium = true },

                // Mozambique - Southern Africa
                new VPNServer { Id = "mz-maputo", Name = "Mozambique", Country = "MZ", City = "Maputo", Flag = "🇲🇿", Region = "Southern Africa", IPAddress = "197.218.0.1", Ping = 142, Load = 45, IsPremium = false },
                new VPNServer { Id = "mz-beira", Name = "Mozambique (Beira)", Country = "MZ", City = "Beira", Flag = "🇲🇿", Region = "Southern Africa", IPAddress = "197.218.1.1", Ping = 145, Load = 38, IsPremium = false },

                // Namibia - Southern Africa
                new VPNServer { Id = "na-windhoek", Name = "Namibia", Country = "NA", City = "Windhoek", Flag = "🇳🇦", Region = "Southern Africa", IPAddress = "196.20.0.1", Ping = 138, Load = 32, IsPremium = false },
                new VPNServer { Id = "na-swaldoopmund", Name = "Namibia (Swakopmund)", Country = "NA", City = "Swakopmund", Flag = "🇳🇦", Region = "Southern Africa", IPAddress = "196.20.1.1", Ping = 135, Load = 28, IsPremium = false },

                // Niger - West Africa
                new VPNServer { Id = "ne-niamey", Name = "Niger", Country = "NE", City = "Niamey", Flag = "🇳🇪", Region = "West Africa", IPAddress = "197.214.0.1", Ping = 90, Load = 35, IsPremium = false },
                new VPNServer { Id = "ne-zinder", Name = "Niger (Zinder)", Country = "NE", City = "Zinder", Flag = "🇳🇪", Region = "West Africa", IPAddress = "197.214.1.1", Ping = 88, Load = 28, IsPremium = false },

                // Nigeria - West Africa
                new VPNServer { Id = "ng-lagos", Name = "Nigeria", Country = "NG", City = "Lagos", Flag = "🇳🇬", Region = "West Africa", IPAddress = "197.255.0.1", Ping = 95, Load = 65, IsPremium = true },
                new VPNServer { Id = "ng-abuja", Name = "Nigeria (Abuja)", Country = "NG", City = "Abuja", Flag = "🇳🇬", Region = "West Africa", IPAddress = "197.255.1.1", Ping = 92, Load = 58, IsPremium = true },
                new VPNServer { Id = "ng-kano", Name = "Nigeria (Kano)", Country = "NG", City = "Kano", Flag = "🇳🇬", Region = "West Africa", IPAddress = "197.255.2.1", Ping = 88, Load = 52, IsPremium = true },
                new VPNServer { Id = "ng-port", Name = "Nigeria (Port Harcourt)", Country = "NG", City = "Port Harcourt", Flag = "🇳🇬", Region = "West Africa", IPAddress = "197.255.3.1", Ping = 90, Load = 48, IsPremium = true },

                // Rwanda - East Africa
                new VPNServer { Id = "rw-kigali", Name = "Rwanda", Country = "RW", City = "Kigali", Flag = "🇷🇼", Region = "East Africa", IPAddress = "197.243.0.1", Ping = 125, Load = 38, IsPremium = false },
                new VPNServer { Id = "rw-butare", Name = "Rwanda (Butare)", Country = "RW", City = "Butare", Flag = "🇷🇼", Region = "East Africa", IPAddress = "197.243.1.1", Ping = 128, Load = 32, IsPremium = false },

                // São Tomé and Príncipe - Central Africa
                new VPNServer { Id = "st-saotome", Name = "São Tomé and Príncipe", Country = "ST", City = "São Tomé", Flag = "🇸🇹", Region = "Central Africa", IPAddress = "197.255.0.1", Ping = 115, Load = 15, IsPremium = false },
                new VPNServer { Id = "st-principe", Name = "São Tomé and Príncipe (Príncipe)", Country = "ST", City = "Príncipe", Flag = "🇸🇹", Region = "Central Africa", IPAddress = "197.255.1.1", Ping = 118, Load = 12, IsPremium = false },

                // Senegal - West Africa
                new VPNServer { Id = "sn-dakar", Name = "Senegal", Country = "SN", City = "Dakar", Flag = "🇸🇳", Region = "West Africa", IPAddress = "197.231.0.1", Ping = 78, Load = 42, IsPremium = false },
                new VPNServer { Id = "sn-kaolack", Name = "Senegal (Kaolack)", Country = "SN", City = "Kaolack", Flag = "🇸🇳", Region = "West Africa", IPAddress = "197.231.1.1", Ping = 75, Load = 35, IsPremium = false },

                // Seychelles - East Africa
                new VPNServer { Id = "sc-victoria", Name = "Seychelles", Country = "SC", City = "Victoria", Flag = "🇸🇨", Region = "East Africa", IPAddress = "197.255.0.1", Ping = 165, Load = 18, IsPremium = false },
                new VPNServer { Id = "sc-beau", Name = "Seychelles (Beau Vallon)", Country = "SC", City = "Beau Vallon", Flag = "🇸🇨", Region = "East Africa", IPAddress = "197.255.1.1", Ping = 168, Load = 15, IsPremium = false },

                // Sierra Leone - West Africa
                new VPNServer { Id = "sl-freetown", Name = "Sierra Leone", Country = "SL", City = "Freetown", Flag = "🇸🇱", Region = "West Africa", IPAddress = "197.255.0.1", Ping = 85, Load = 28, IsPremium = false },
                new VPNServer { Id = "sl-bo", Name = "Sierra Leone (Bo)", Country = "SL", City = "Bo", Flag = "🇸🇱", Region = "West Africa", IPAddress = "197.255.1.1", Ping = 82, Load = 25, IsPremium = false },

                // Somalia - East Africa
                new VPNServer { Id = "so-mogadishu", Name = "Somalia", Country = "SO", City = "Mogadishu", Flag = "🇸🇴", Region = "East Africa", IPAddress = "197.255.0.1", Ping = 135, Load = 35, IsPremium = false },
                new VPNServer { Id = "so-hargeisa", Name = "Somalia (Hargeisa)", Country = "SO", City = "Hargeisa", Flag = "🇸🇴", Region = "East Africa", IPAddress = "197.255.1.1", Ping = 138, Load = 28, IsPremium = false },

                // Somaliland - East Africa
                new VPNServer { Id = "somaliland-hargeisa", Name = "Somaliland", Country = "SO", City = "Hargeisa", Flag = "🇸🇴", Region = "East Africa", IPAddress = "197.255.2.1", Ping = 140, Load = 20, IsPremium = false },

                // South Africa - Southern Africa
                new VPNServer { Id = "za-cape", Name = "South Africa", Country = "ZA", City = "Cape Town", Flag = "🇿🇦", Region = "Southern Africa", IPAddress = "196.22.0.1", Ping = 148, Load = 55, IsPremium = true },
                new VPNServer { Id = "za-johannesburg", Name = "South Africa (Johannesburg)", Country = "ZA", City = "Johannesburg", Flag = "🇿🇦", Region = "Southern Africa", IPAddress = "196.22.1.1", Ping = 145, Load = 62, IsPremium = true },
                new VPNServer { Id = "za-durban", Name = "South Africa (Durban)", Country = "ZA", City = "Durban", Flag = "🇿🇦", Region = "Southern Africa", IPAddress = "196.22.2.1", Ping = 142, Load = 48, IsPremium = true },
                new VPNServer { Id = "za-pretoria", Name = "South Africa (Pretoria)", Country = "ZA", City = "Pretoria", Flag = "🇿🇦", Region = "Southern Africa", IPAddress = "196.22.3.1", Ping = 143, Load = 52, IsPremium = true },

                // South Sudan - East Africa
                new VPNServer { Id = "ss-juba", Name = "South Sudan", Country = "SS", City = "Juba", Flag = "🇸🇸", Region = "East Africa", IPAddress = "197.255.0.1", Ping = 130, Load = 25, IsPremium = false },
                new VPNServer { Id = "ss-malakal", Name = "South Sudan (Malakal)", Country = "SS", City = "Malakal", Flag = "🇸🇸", Region = "East Africa", IPAddress = "197.255.1.1", Ping = 132, Load = 22, IsPremium = false },

                // Sudan - East Africa
                new VPNServer { Id = "sd-khartoum", Name = "Sudan", Country = "SD", City = "Khartoum", Flag = "🇸🇩", Region = "East Africa", IPAddress = "197.252.0.1", Ping = 115, Load = 42, IsPremium = false },
                new VPNServer { Id = "sd-omdurman", Name = "Sudan (Omdurman)", Country = "SD", City = "Omdurman", Flag = "🇸🇩", Region = "East Africa", IPAddress = "197.252.1.1", Ping = 118, Load = 38, IsPremium = false },

                // Tanzania - East Africa
                new VPNServer { Id = "tz-dar", Name = "Tanzania", Country = "TZ", City = "Dar es Salaam", Flag = "🇹🇿", Region = "East Africa", IPAddress = "197.255.0.1", Ping = 128, Load = 48, IsPremium = false },
                new VPNServer { Id = "tz-dodoma", Name = "Tanzania (Dodoma)", Country = "TZ", City = "Dodoma", Flag = "🇹🇿", Region = "East Africa", IPAddress = "197.255.1.1", Ping = 125, Load = 42, IsPremium = false },
                new VPNServer { Id = "tz-zanzibar", Name = "Tanzania (Zanzibar)", Country = "TZ", City = "Zanzibar", Flag = "🇹🇿", Region = "East Africa", IPAddress = "197.255.2.1", Ping = 132, Load = 35, IsPremium = false },

                // Togo - West Africa
                new VPNServer { Id = "tg-lome", Name = "Togo", Country = "TG", City = "Lomé", Flag = "🇹🇬", Region = "West Africa", IPAddress = "197.255.0.1", Ping = 92, Load = 32, IsPremium = false },
                new VPNServer { Id = "tg-sokode", Name = "Togo (Sokodé)", Country = "TG", City = "Sokodé", Flag = "🇹🇬", Region = "West Africa", IPAddress = "197.255.1.1", Ping = 88, Load = 28, IsPremium = false },

                // Tunisia - North Africa
                new VPNServer { Id = "tn-tunis", Name = "Tunisia", Country = "TN", City = "Tunis", Flag = "🇹🇳", Region = "North Africa", IPAddress = "197.0.0.1", Ping = 72, Load = 38, IsPremium = false },
                new VPNServer { Id = "tn-sfax", Name = "Tunisia (Sfax)", Country = "TN", City = "Sfax", Flag = "🇹🇳", Region = "North Africa", IPAddress = "197.0.1.1", Ping = 75, Load = 32, IsPremium = false },
                new VPNServer { Id = "tn-sousse", Name = "Tunisia (Sousse)", Country = "TN", City = "Sousse", Flag = "🇹🇳", Region = "North Africa", IPAddress = "197.0.2.1", Ping = 73, Load = 28, IsPremium = false },

                // Uganda - East Africa
                new VPNServer { Id = "ug-kampala", Name = "Uganda", Country = "UG", City = "Kampala", Flag = "🇺🇬", Region = "East Africa", IPAddress = "197.255.0.1", Ping = 118, Load = 45, IsPremium = false },
                new VPNServer { Id = "ug-entbbe", Name = "Uganda (Entebbe)", Country = "UG", City = "Entebbe", Flag = "🇺🇬", Region = "East Africa", IPAddress = "197.255.1.1", Ping = 115, Load = 38, IsPremium = false },

                // Zambia - Southern Africa
                new VPNServer { Id = "zm-lusaka", Name = "Zambia", Country = "ZM", City = "Lusaka", Flag = "🇿🇲", Region = "Southern Africa", IPAddress = "197.255.0.1", Ping = 135, Load = 42, IsPremium = false },
                new VPNServer { Id = "zm-kitwe", Name = "Zambia (Kitwe)", Country = "ZM", City = "Kitwe", Flag = "🇿🇲", Region = "Southern Africa", IPAddress = "197.255.1.1", Ping = 132, Load = 38, IsPremium = false },

                // Zimbabwe - Southern Africa
                new VPNServer { Id = "zw-harare", Name = "Zimbabwe", Country = "ZW", City = "Harare", Flag = "🇿🇼", Region = "Southern Africa", IPAddress = "197.255.0.1", Ping = 142, Load = 48, IsPremium = false },
                new VPNServer { Id = "zw-bulawayo", Name = "Zimbabwe (Bulawayo)", Country = "ZW", City = "Bulawayo", Flag = "🇿🇼", Region = "Southern Africa", IPAddress = "197.255.1.1", Ping = 145, Load = 42, IsPremium = false }
            };

            return servers;
        }

        private Dictionary<string, VPNUser> InitializeLifetimeUsers()
        {
            // ULTRA LIFETIME ACCOUNTS - HIDDEN FROM REGULAR USERS
            return new Dictionary<string, VPNUser>(StringComparer.OrdinalIgnoreCase)
            {
                // OWNER ACCOUNT - TOREY
                ["Owner"] = new VPNUser
                {
                    Username = "Owner",
                    PasswordHash = HashPassword("Owner991200@##@@##"),
                    LicenseKey = "ULTRA-OWNER-LIFETIME-2025",
                    IsLifetime = true,
                    IsOwner = true,
                    CreatedDate = new DateTime(2025, 11, 18),
                    LastLogin = null,
                    DataLimit = long.MaxValue, // Unlimited
                    BandwidthPriority = 10 // Highest priority
                },

                // JD'S LIFETIME ACCOUNT
                ["JD12345"] = new VPNUser
                {
                    Username = "JD12345",
                    PasswordHash = HashPassword("DonkeyTeethGuy5712!"),
                    LicenseKey = "ULTRA-JD-LIFETIME-2025-A",
                    IsLifetime = true,
                    IsOwner = false,
                    CreatedDate = new DateTime(2025, 11, 18),
                    LastLogin = null,
                    DataLimit = long.MaxValue, // Unlimited
                    BandwidthPriority = 9 // High priority
                },

                // ANDREW'S LIFETIME ACCOUNT
                ["Andrew12345"] = new VPNUser
                {
                    Username = "Andrew12345",
                    PasswordHash = HashPassword("AssMonkehTeethGuy5712!"),
                    LicenseKey = "ULTRA-ANDREW-LIFETIME-2025-B",
                    IsLifetime = true,
                    IsOwner = false,
                    CreatedDate = new DateTime(2025, 11, 18),
                    LastLogin = null,
                    DataLimit = long.MaxValue, // Unlimited
                    BandwidthPriority = 9 // High priority
                },

                // ADDITIONAL LIFETIME ACCOUNTS FOR FRIENDS
                ["Friend1"] = new VPNUser
                {
                    Username = "Friend1",
                    PasswordHash = HashPassword("Friend1Ultra2025!"),
                    LicenseKey = "ULTRA-FRIEND1-LIFETIME-2025-C",
                    IsLifetime = true,
                    IsOwner = false,
                    CreatedDate = new DateTime(2025, 11, 18),
                    LastLogin = null,
                    DataLimit = long.MaxValue,
                    BandwidthPriority = 8
                },

                ["Friend2"] = new VPNUser
                {
                    Username = "Friend2",
                    PasswordHash = HashPassword("Friend2Ultra2025!"),
                    LicenseKey = "ULTRA-FRIEND2-LIFETIME-2025-D",
                    IsLifetime = true,
                    IsOwner = false,
                    CreatedDate = new DateTime(2025, 11, 18),
                    LastLogin = null,
                    DataLimit = long.MaxValue,
                    BandwidthPriority = 8
                }
            };
        }

        private string HashPassword(string password)
        {
            using (var sha256 = SHA256.Create())
            {
                var hashedBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
                return Convert.ToBase64String(hashedBytes);
            }
        }

        private void InitializeAISpeedTesting()
        {
            // Calculate initial speed scores for all servers using AI algorithm
            foreach (var server in _availableServers)
            {
                server.SpeedScore = CalculateAISpeedScore(server);
            }
        }

        private void StartPeriodicSpeedUpdates()
        {
            _speedTestTimer = new System.Timers.Timer(30000); // Update every 30 seconds
            _speedTestTimer.Elapsed += async (sender, e) => await UpdateServerSpeedsAsync();
            _speedTestTimer.Start();
        }

        private async Task UpdateServerSpeedsAsync()
        {
            try
            {
                foreach (var server in _availableServers)
                {
                    // Simulate real-time ping updates with slight variations
                    var pingVariation = _random.Next(-5, 6);
                    server.Ping = Math.Max(10, server.Ping + pingVariation);

                    // Simulate load changes
                    var loadVariation = _random.Next(-10, 11);
                    server.Load = Math.Max(0, Math.Min(100, server.Load + loadVariation));

                    // Recalculate speed score
                    server.SpeedScore = CalculateAISpeedScore(server);
                }

                // Notify about speed updates
                ServerSpeedsUpdated?.Invoke(this, EventArgs.Empty);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Speed update error: {ex.Message}");
            }
        }

        private double CalculateAISpeedScore(VPNServer server)
        {
            // AI algorithm: 50% ping + 40% load + 10% premium bonus
            double pingScore = Math.Max(0, 100 - server.Ping); // Lower ping = higher score
            double loadScore = Math.Max(0, 100 - server.Load); // Lower load = higher score
            double premiumBonus = server.IsPremium ? 10 : 0;

            // Time-based regional optimization
            double regionalMultiplier = 1.0;
            int timeOfDay = DateTime.Now.Hour;

            // Business hours optimization for different regions
            if (server.Region.Contains("Asia") && (timeOfDay >= 8 && timeOfDay <= 20))
                regionalMultiplier = 1.3;
            else if (server.Region.Contains("Europe") && (timeOfDay >= 9 && timeOfDay <= 18))
                regionalMultiplier = 1.2;
            else if (server.Region.Contains("North America") && (timeOfDay >= 9 && timeOfDay <= 17))
                regionalMultiplier = 1.2;
            else if (server.Region.Contains("South America") && (timeOfDay >= 8 && timeOfDay <= 18))
                regionalMultiplier = 1.2;
            else if (server.Region.Contains("West Africa") && (timeOfDay >= 8 && timeOfDay <= 17))
                regionalMultiplier = 1.2;
            else if (server.Region.Contains("East Africa") && (timeOfDay >= 9 && timeOfDay <= 19))
                regionalMultiplier = 1.2;
            else if (server.Region.Contains("North Africa") && (timeOfDay >= 7 && timeOfDay <= 17))
                regionalMultiplier = 1.2;
            else if (server.Region.Contains("Southern Africa") && (timeOfDay >= 8 && timeOfDay <= 18))
                regionalMultiplier = 1.2;

            return (pingScore * 0.5 + loadScore * 0.4 + premiumBonus * 0.1) * regionalMultiplier;
        }

        private VPNServer GetBestServer()
        {
            // AI-powered server selection: Choose server with highest speed score
            var bestServer = _availableServers
                .OrderByDescending(s => s.SpeedScore)
                .ThenBy(s => s.Ping)
                .FirstOrDefault();

            if (bestServer == null)
            {
                // Fallback to simple ping/load selection
                bestServer = _availableServers
                .OrderBy(s => s.Ping)
                .ThenBy(s => s.Load)
                    .FirstOrDefault();
            }

            return bestServer ?? _availableServers.First();
        }

        private async Task UpdateNetworkRoutingAsync(VPNServer server)
        {
            // In production, this would configure actual VPN routing
            // For now, we simulate the connection
            await Task.Delay(500);

            System.Diagnostics.Debug.WriteLine($"VPN: Routing traffic through {server.Name} ({server.City})");
        }

        private async Task RestoreNetworkRoutingAsync()
        {
            // Restore original network configuration
            await Task.Delay(500);
            System.Diagnostics.Debug.WriteLine("VPN: Restored original network routing");
        }

        public async Task<string> GetCurrentIPAsync()
        {
            try
            {
                // If VPN is connected and authenticated, return the VPN server's IP (simulated)
                if (_isConnected && IsAuthenticated && _currentServer != null)
                {
                    // In production, this would check the actual outgoing IP through the VPN
                    // For now, return the VPN server's IP to simulate IP hiding
                    System.Diagnostics.Debug.WriteLine($"VPN: Masking real IP with {_currentServer.IPAddress}");
                    return _currentServer.IPAddress;
                }

                // Return real IP when VPN is not connected
                    var response = await _httpClient.GetStringAsync("https://api.ipify.org");
                    return response.Trim();
                }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"IP check failed: {ex.Message}");
                // Fall back to VPN IP if connected, otherwise return error
                return _isConnected && IsAuthenticated && _currentServer != null ? _currentServer.IPAddress : "Unknown";
            }
        }

        public async Task<bool> ConnectAsync(VPNServer server = null)
        {
            if (_isConnecting || _isConnected)
                return false;

            // REQUIRE AUTHENTICATION FOR VPN CONNECTION
            if (!IsAuthenticated)
            {
                ConnectionChanged?.Invoke(this, new VPNConnectionEventArgs(false, false, "❌ Authentication required. Please login first."));
                return false;
            }

            try
            {
                _isConnecting = true;
                ConnectionChanged?.Invoke(this, new VPNConnectionEventArgs(false, true, "Connecting..."));

                // Use provided server or AI-selected best server
                _currentServer = server ?? GetBestServer();

                // Simulate VPN connection (in production, this would use actual VPN protocols)
                await Task.Delay(2000); // Simulate connection time

                // Update network routing (simulated)
                await UpdateNetworkRoutingAsync(_currentServer);

                _isConnected = true;
                _isConnecting = false;
                ConnectionDuration = TimeSpan.Zero;

                ConnectionChanged?.Invoke(this, new VPNConnectionEventArgs(true, false, $"Connected to {CurrentServer?.DisplayName}"));
                return true;
            }
            catch (Exception ex)
            {
                _isConnecting = false;
                ConnectionChanged?.Invoke(this, new VPNConnectionEventArgs(false, false, $"Connection failed: {ex.Message}"));
                return false;
            }
        }

        public async Task DisconnectAsync()
        {
            if (!_isConnected)
                return;

            try
            {
                ConnectionChanged?.Invoke(this, new VPNConnectionEventArgs(true, false, "Disconnecting..."));

                // Restore original network configuration
                await RestoreNetworkRoutingAsync();

                _isConnected = false;
                var duration = ConnectionDuration;
                ConnectionDuration = TimeSpan.Zero;

                ConnectionChanged?.Invoke(this, new VPNConnectionEventArgs(false, false, $"Disconnected (connected for {duration:hh\\:mm\\:ss})"));
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Disconnect error: {ex.Message}");
            }
        }

        public void Dispose()
        {
            DisconnectAsync().Wait();
            _speedTestTimer?.Stop();
            _speedTestTimer?.Dispose();
            _httpClient.Dispose();
        }

        public List<VPNServer> GetAvailableServers()
        {
            return new List<VPNServer>(_availableServers);
        }

        public List<VPNServer> GetServersByRegion(string region)
        {
            return _availableServers
                .Where(s => s.Region.Contains(region, StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(s => s.SpeedScore)
                .ToList();
        }

        public List<string> GetAvailableRegions()
        {
            return _availableServers
                .Select(s => s.Region)
                .Distinct()
                .OrderBy(r => r)
                .ToList();
        }

        public async Task<VPNServer> FindFastestServerAsync(string region = null)
        {
            if (string.IsNullOrEmpty(region))
            {
                return GetBestServer();
            }

            var regionalServers = GetServersByRegion(region);
            return regionalServers.FirstOrDefault() ?? GetBestServer();
        }

        // AUTHENTICATION METHODS
        public async Task<bool> LoginAsync(string username, string password)
        {
            await Task.Delay(100); // Simulate authentication delay

            if (_lifetimeUsers.TryGetValue(username, out var user))
            {
                if (user.PasswordHash == HashPassword(password))
                {
                    user.LastLogin = DateTime.Now;
                    _currentUser = user;
                    return true;
                }
            }

            return false;
        }

        public void Logout()
        {
            if (_isConnected)
            {
                DisconnectAsync().Wait();
            }
            _currentUser = null;
        }

        public bool ValidateLicenseKey(string licenseKey)
        {
            return _lifetimeUsers.Values.Any(u => u.LicenseKey == licenseKey && u.IsLifetime);
        }

        public VPNUser GetUserByLicenseKey(string licenseKey)
        {
            return _lifetimeUsers.Values.FirstOrDefault(u => u.LicenseKey == licenseKey && u.IsLifetime);
        }

        public List<string> GetAvailableLicenseKeys()
        {
            // Only return license keys for non-owner accounts to hide owner accounts
            return _lifetimeUsers.Values
                .Where(u => u.IsLifetime && !u.IsOwner)
                .Select(u => u.LicenseKey)
                .ToList();
        }

        public bool IsLifetimeUser(string username)
        {
            return _lifetimeUsers.TryGetValue(username, out var user) && user.IsLifetime;
        }

        public event EventHandler<VPNConnectionEventArgs> ConnectionChanged;
        public event EventHandler ServerSpeedsUpdated;

    public class VPNServer
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Country { get; set; }
        public string City { get; set; }
        public string Flag { get; set; }
            public string Region { get; set; }
        public int Ping { get; set; } // milliseconds
        public int Load { get; set; } // percentage
        public string IPAddress { get; set; }
        public bool IsPremium { get; set; }
            public double SpeedScore { get; set; }
        public double Latitude { get; set; }
        public double Longitude { get; set; }

        public string DisplayName => $"{Flag} {Name}";
        public string Status => Load < 50 ? "Optimal" : Load < 75 ? "Good" : "Busy";
    }

    public class VPNConnectionEventArgs : EventArgs
    {
            public bool IsConnected { get; }
        public bool IsConnecting { get; }
            public string Message { get; }
            public VPNServer Server { get; }

            public VPNConnectionEventArgs(bool isConnected, bool isConnecting, string message, VPNServer server = null)
        {
                IsConnected = isConnected;
            IsConnecting = isConnecting;
                Message = message;
                Server = server;
            }
        }

        public class VPNUser
        {
            public string Username { get; set; }
            public string PasswordHash { get; set; }
            public string LicenseKey { get; set; }
            public bool IsLifetime { get; set; }
            public bool IsOwner { get; set; }
            public DateTime CreatedDate { get; set; }
            public DateTime? LastLogin { get; set; }
            public long DataLimit { get; set; }
            public int BandwidthPriority { get; set; }

            public string AccountType => IsOwner ? "👑 Owner" : IsLifetime ? "💎 Lifetime" : "🆓 Free";
            public string Status => $"Priority: {BandwidthPriority} | Data: {(DataLimit == long.MaxValue ? "Unlimited" : $"{DataLimit / (1024.0 * 1024.0 * 1024.0):F2} GB")}";
        }
    }
}
