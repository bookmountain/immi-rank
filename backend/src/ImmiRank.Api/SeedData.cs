using ImmiRank.Data.Entities;

namespace ImmiRank.Api;

public static class SeedData
{
    /// <summary>
    /// Common ANZSCO occupations from the MLTSSL and STSOL lists.
    /// Source: Department of Home Affairs skilled occupation lists.
    /// </summary>
    public static List<Occupation> GetOccupations() =>
    [
        // ICT
        new() { Code = "261311", Title = "Analyst Programmer", SkillLevel = 1, OnMltssl = true, OnStsol = false },
        new() { Code = "261312", Title = "Developer Programmer", SkillLevel = 1, OnMltssl = true, OnStsol = false },
        new() { Code = "261313", Title = "Software Engineer", SkillLevel = 1, OnMltssl = true, OnStsol = false },
        new() { Code = "261314", Title = "Software Tester", SkillLevel = 1, OnMltssl = false, OnStsol = true },
        new() { Code = "261111", Title = "ICT Business Analyst", SkillLevel = 1, OnMltssl = true, OnStsol = false },
        new() { Code = "261112", Title = "Systems Analyst", SkillLevel = 1, OnMltssl = true, OnStsol = false },
        new() { Code = "262111", Title = "Database Administrator", SkillLevel = 1, OnMltssl = true, OnStsol = false },
        new() { Code = "262112", Title = "ICT Security Specialist", SkillLevel = 1, OnMltssl = true, OnStsol = false },
        new() { Code = "262113", Title = "Systems Administrator", SkillLevel = 1, OnMltssl = true, OnStsol = false },
        new() { Code = "263111", Title = "Computer Network and Systems Engineer", SkillLevel = 1, OnMltssl = true, OnStsol = false },
        new() { Code = "263112", Title = "Network Administrator", SkillLevel = 1, OnMltssl = false, OnStsol = true },
        new() { Code = "263113", Title = "Network Analyst", SkillLevel = 1, OnMltssl = false, OnStsol = true },
        new() { Code = "135111", Title = "Chief Information Officer", SkillLevel = 1, OnMltssl = true, OnStsol = false },
        new() { Code = "135112", Title = "ICT Project Manager", SkillLevel = 1, OnMltssl = true, OnStsol = false },
        new() { Code = "135199", Title = "ICT Managers nec", SkillLevel = 1, OnMltssl = true, OnStsol = false },
        new() { Code = "261211", Title = "Multimedia Specialist", SkillLevel = 1, OnMltssl = false, OnStsol = true },
        new() { Code = "261212", Title = "Web Developer", SkillLevel = 1, OnMltssl = false, OnStsol = true },
        new() { Code = "263211", Title = "ICT Quality Assurance Engineer", SkillLevel = 1, OnMltssl = false, OnStsol = true },
        new() { Code = "263212", Title = "ICT Support Engineer", SkillLevel = 1, OnMltssl = false, OnStsol = true },
        new() { Code = "263213", Title = "ICT Systems Test Engineer", SkillLevel = 1, OnMltssl = false, OnStsol = true },
        new() { Code = "261399", Title = "Software and Applications Programmers nec", SkillLevel = 1, OnMltssl = true, OnStsol = false },

        // Engineering
        new() { Code = "233111", Title = "Chemical Engineer", SkillLevel = 1, OnMltssl = true, OnStsol = false },
        new() { Code = "233112", Title = "Materials Engineer", SkillLevel = 1, OnMltssl = true, OnStsol = false },
        new() { Code = "233211", Title = "Civil Engineer", SkillLevel = 1, OnMltssl = true, OnStsol = false },
        new() { Code = "233212", Title = "Geotechnical Engineer", SkillLevel = 1, OnMltssl = true, OnStsol = false },
        new() { Code = "233214", Title = "Structural Engineer", SkillLevel = 1, OnMltssl = true, OnStsol = false },
        new() { Code = "233215", Title = "Transport Engineer", SkillLevel = 1, OnMltssl = true, OnStsol = false },
        new() { Code = "233311", Title = "Electrical Engineer", SkillLevel = 1, OnMltssl = true, OnStsol = false },
        new() { Code = "233411", Title = "Electronics Engineer", SkillLevel = 1, OnMltssl = true, OnStsol = false },
        new() { Code = "233511", Title = "Industrial Engineer", SkillLevel = 1, OnMltssl = true, OnStsol = false },
        new() { Code = "233512", Title = "Mechanical Engineer", SkillLevel = 1, OnMltssl = true, OnStsol = false },
        new() { Code = "233513", Title = "Production or Plant Engineer", SkillLevel = 1, OnMltssl = true, OnStsol = false },
        new() { Code = "233611", Title = "Mining Engineer (Excluding Petroleum)", SkillLevel = 1, OnMltssl = true, OnStsol = false },
        new() { Code = "233612", Title = "Petroleum Engineer", SkillLevel = 1, OnMltssl = true, OnStsol = false },
        new() { Code = "233999", Title = "Engineering Professionals nec", SkillLevel = 1, OnMltssl = true, OnStsol = false },
        new() { Code = "233213", Title = "Quantity Surveyor", SkillLevel = 1, OnMltssl = true, OnStsol = false },
        new() { Code = "233916", Title = "Naval Architect", SkillLevel = 1, OnMltssl = true, OnStsol = false },

        // Accounting & Finance
        new() { Code = "221111", Title = "Accountant (General)", SkillLevel = 1, OnMltssl = true, OnStsol = false },
        new() { Code = "221112", Title = "Management Accountant", SkillLevel = 1, OnMltssl = true, OnStsol = false },
        new() { Code = "221113", Title = "Taxation Accountant", SkillLevel = 1, OnMltssl = true, OnStsol = false },
        new() { Code = "221213", Title = "External Auditor", SkillLevel = 1, OnMltssl = true, OnStsol = false },
        new() { Code = "221214", Title = "Internal Auditor", SkillLevel = 1, OnMltssl = true, OnStsol = false },
        new() { Code = "222311", Title = "Financial Investment Adviser", SkillLevel = 1, OnMltssl = false, OnStsol = true },
        new() { Code = "222312", Title = "Financial Investment Manager", SkillLevel = 1, OnMltssl = false, OnStsol = true },

        // Health
        new() { Code = "253111", Title = "General Practitioner", SkillLevel = 1, OnMltssl = true, OnStsol = false },
        new() { Code = "253112", Title = "Resident Medical Officer", SkillLevel = 1, OnMltssl = true, OnStsol = false },
        new() { Code = "254111", Title = "Midwife", SkillLevel = 1, OnMltssl = true, OnStsol = false },
        new() { Code = "254411", Title = "Nurse Practitioner", SkillLevel = 1, OnMltssl = true, OnStsol = false },
        new() { Code = "254412", Title = "Registered Nurse (Aged Care)", SkillLevel = 1, OnMltssl = true, OnStsol = false },
        new() { Code = "254413", Title = "Registered Nurse (Child and Family Health)", SkillLevel = 1, OnMltssl = true, OnStsol = false },
        new() { Code = "254414", Title = "Registered Nurse (Community Health)", SkillLevel = 1, OnMltssl = true, OnStsol = false },
        new() { Code = "254415", Title = "Registered Nurse (Critical Care and Emergency)", SkillLevel = 1, OnMltssl = true, OnStsol = false },
        new() { Code = "254418", Title = "Registered Nurse (Medical)", SkillLevel = 1, OnMltssl = true, OnStsol = false },
        new() { Code = "254421", Title = "Registered Nurse (Medical Practice)", SkillLevel = 1, OnMltssl = true, OnStsol = false },
        new() { Code = "254422", Title = "Registered Nurse (Mental Health)", SkillLevel = 1, OnMltssl = true, OnStsol = false },
        new() { Code = "254423", Title = "Registered Nurse (Perioperative)", SkillLevel = 1, OnMltssl = true, OnStsol = false },
        new() { Code = "254424", Title = "Registered Nurse (Surgical)", SkillLevel = 1, OnMltssl = true, OnStsol = false },
        new() { Code = "254499", Title = "Registered Nurses nec", SkillLevel = 1, OnMltssl = true, OnStsol = false },
        new() { Code = "252411", Title = "Occupational Therapist", SkillLevel = 1, OnMltssl = true, OnStsol = false },
        new() { Code = "252511", Title = "Physiotherapist", SkillLevel = 1, OnMltssl = true, OnStsol = false },
        new() { Code = "252711", Title = "Audiologist", SkillLevel = 1, OnMltssl = true, OnStsol = false },
        new() { Code = "252712", Title = "Speech Pathologist", SkillLevel = 1, OnMltssl = true, OnStsol = false },

        // Science & Data
        new() { Code = "224711", Title = "Management Consultant", SkillLevel = 1, OnMltssl = false, OnStsol = true },
        new() { Code = "224712", Title = "Organisation and Methods Analyst", SkillLevel = 1, OnMltssl = false, OnStsol = true },
        new() { Code = "224999", Title = "Information and Organisation Professionals nec", SkillLevel = 1, OnMltssl = false, OnStsol = true },
        new() { Code = "225113", Title = "Marketing Specialist", SkillLevel = 1, OnMltssl = false, OnStsol = true },
        new() { Code = "234599", Title = "Life Scientists nec", SkillLevel = 1, OnMltssl = true, OnStsol = false },

        // Trades
        new() { Code = "321211", Title = "Motor Mechanic (General)", SkillLevel = 3, OnMltssl = true, OnStsol = false },
        new() { Code = "321212", Title = "Diesel Motor Mechanic", SkillLevel = 3, OnMltssl = true, OnStsol = false },
        new() { Code = "322311", Title = "Metal Fabricator", SkillLevel = 3, OnMltssl = true, OnStsol = false },
        new() { Code = "322313", Title = "Welder (First Class)", SkillLevel = 3, OnMltssl = true, OnStsol = false },
        new() { Code = "323211", Title = "Fitter (General)", SkillLevel = 3, OnMltssl = true, OnStsol = false },
        new() { Code = "323212", Title = "Fitter and Turner", SkillLevel = 3, OnMltssl = true, OnStsol = false },
        new() { Code = "331111", Title = "Bricklayer", SkillLevel = 3, OnMltssl = true, OnStsol = false },
        new() { Code = "331211", Title = "Carpenter and Joiner", SkillLevel = 3, OnMltssl = true, OnStsol = false },
        new() { Code = "331212", Title = "Carpenter", SkillLevel = 3, OnMltssl = true, OnStsol = false },
        new() { Code = "331213", Title = "Joiner", SkillLevel = 3, OnMltssl = true, OnStsol = false },
        new() { Code = "332111", Title = "Floor Finisher", SkillLevel = 3, OnMltssl = false, OnStsol = true },
        new() { Code = "332211", Title = "Painting Trades Worker", SkillLevel = 3, OnMltssl = false, OnStsol = true },
        new() { Code = "333111", Title = "Glazier", SkillLevel = 3, OnMltssl = false, OnStsol = true },
        new() { Code = "333211", Title = "Fibrous Plasterer", SkillLevel = 3, OnMltssl = false, OnStsol = true },
        new() { Code = "333212", Title = "Solid Plasterer", SkillLevel = 3, OnMltssl = false, OnStsol = true },
        new() { Code = "334111", Title = "Plumber (General)", SkillLevel = 3, OnMltssl = true, OnStsol = false },
        new() { Code = "334112", Title = "Airconditioning and Mechanical Services Plumber", SkillLevel = 3, OnMltssl = true, OnStsol = false },
        new() { Code = "334113", Title = "Drainer", SkillLevel = 3, OnMltssl = true, OnStsol = false },
        new() { Code = "334114", Title = "Gasfitter", SkillLevel = 3, OnMltssl = true, OnStsol = false },
        new() { Code = "341111", Title = "Electrician (General)", SkillLevel = 3, OnMltssl = true, OnStsol = false },
        new() { Code = "341112", Title = "Electrician (Special Class)", SkillLevel = 3, OnMltssl = true, OnStsol = false },
        new() { Code = "342111", Title = "Airconditioning and Refrigeration Mechanic", SkillLevel = 3, OnMltssl = true, OnStsol = false },
        new() { Code = "342211", Title = "Electrical Linesworker", SkillLevel = 3, OnMltssl = true, OnStsol = false },
        new() { Code = "342313", Title = "Electronic Equipment Trades Worker", SkillLevel = 3, OnMltssl = true, OnStsol = false },
        new() { Code = "342314", Title = "Electronic Instrument Trades Worker (General)", SkillLevel = 3, OnMltssl = true, OnStsol = false },
        new() { Code = "351311", Title = "Chef", SkillLevel = 2, OnMltssl = false, OnStsol = true },
        new() { Code = "351411", Title = "Cook", SkillLevel = 3, OnMltssl = false, OnStsol = true },

        // Education
        new() { Code = "241111", Title = "Early Childhood (Pre-Primary School) Teacher", SkillLevel = 1, OnMltssl = true, OnStsol = false },
        new() { Code = "241411", Title = "Secondary School Teacher", SkillLevel = 1, OnMltssl = true, OnStsol = false },
        new() { Code = "241511", Title = "Special Needs Teacher", SkillLevel = 1, OnMltssl = true, OnStsol = false },
        new() { Code = "242111", Title = "University Lecturer", SkillLevel = 1, OnMltssl = true, OnStsol = false },

        // Architecture & Design
        new() { Code = "232111", Title = "Architect", SkillLevel = 1, OnMltssl = true, OnStsol = false },
        new() { Code = "232112", Title = "Landscape Architect", SkillLevel = 1, OnMltssl = true, OnStsol = false },
        new() { Code = "232511", Title = "Interior Designer", SkillLevel = 1, OnMltssl = false, OnStsol = true },
        new() { Code = "232611", Title = "Urban and Regional Planner", SkillLevel = 1, OnMltssl = false, OnStsol = true },

        // Social & Welfare
        new() { Code = "272511", Title = "Social Worker", SkillLevel = 1, OnMltssl = true, OnStsol = false },
        new() { Code = "272612", Title = "Recreation Officer", SkillLevel = 1, OnMltssl = false, OnStsol = true },
        new() { Code = "272613", Title = "Welfare Worker", SkillLevel = 1, OnMltssl = false, OnStsol = true },

        // Agricultural & Environmental
        new() { Code = "234111", Title = "Agricultural Consultant", SkillLevel = 1, OnMltssl = true, OnStsol = false },
        new() { Code = "234112", Title = "Agricultural Scientist", SkillLevel = 1, OnMltssl = true, OnStsol = false },
        new() { Code = "234211", Title = "Chemist", SkillLevel = 1, OnMltssl = true, OnStsol = false },
        new() { Code = "234311", Title = "Conservation Officer", SkillLevel = 1, OnMltssl = false, OnStsol = true },
        new() { Code = "234312", Title = "Environmental Consultant", SkillLevel = 1, OnMltssl = false, OnStsol = true },
        new() { Code = "234313", Title = "Environmental Research Scientist", SkillLevel = 1, OnMltssl = false, OnStsol = true },
        new() { Code = "234411", Title = "Geologist", SkillLevel = 1, OnMltssl = true, OnStsol = false },
        new() { Code = "234511", Title = "Life Scientist (General)", SkillLevel = 1, OnMltssl = true, OnStsol = false },
        new() { Code = "234514", Title = "Biotechnologist", SkillLevel = 1, OnMltssl = true, OnStsol = false },
        new() { Code = "234515", Title = "Botanist", SkillLevel = 1, OnMltssl = true, OnStsol = false },
        new() { Code = "234611", Title = "Medical Laboratory Scientist", SkillLevel = 1, OnMltssl = true, OnStsol = false },
    ];
}
