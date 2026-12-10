using LoqaHR.Access.Models.EmployeeRelations;

namespace LoqaHR.Services.EmployeeRelations
{
    /// <summary>
    /// Starting list for a company, modelled on the violations and penalties table of the model work
    /// regulation (لائحة تنظيم العمل النموذجية) under the Saudi labor law. HR edits it after the legal
    /// adviser's review: nothing here is applied before HR loads it.
    /// Steps: penalty of the 1st, 2nd, 3rd and 4th occurrence within the recurrence period.
    /// </summary>
    public static class ErDefaults
    {
        private static (PenaltyType, decimal) W => (PenaltyType.Warning, 0);
        private static (PenaltyType, decimal) P(decimal pct) => (PenaltyType.WagePercent, pct);
        private static (PenaltyType, decimal) D(decimal days) => (PenaltyType.WageDays, days);
        private static (PenaltyType, decimal) S(decimal days) => (PenaltyType.Suspension, days);
        private static (PenaltyType, decimal) FA => (PenaltyType.DismissalWithAward, 0);
        private static (PenaltyType, decimal) F => (PenaltyType.DismissalWithoutAward, 0);

        public static readonly (string Code, ViolationCategory Category, string Name, (PenaltyType Type, decimal Value)[] Steps)[] Violations =
        {
            // ---------------------------------------------------------------- work hours
            ("WH-01", ViolationCategory.WorkHours, "التأخر عن موعد الحضور حتى 15 دقيقة دون إذن أو عذر مقبول، دون أن يترتب عليه تعطيل عمال آخرين", new[] { W, P(5), P(10), P(20) }),
            ("WH-02", ViolationCategory.WorkHours, "التأخر عن موعد الحضور حتى 15 دقيقة دون إذن أو عذر مقبول، إذا ترتب عليه تعطيل عمال آخرين", new[] { P(5), P(10), P(25), P(50) }),
            ("WH-03", ViolationCategory.WorkHours, "التأخر عن موعد الحضور أكثر من 15 دقيقة حتى 30 دقيقة دون إذن أو عذر مقبول، دون تعطيل عمال آخرين", new[] { P(10), P(15), P(25), P(50) }),
            ("WH-04", ViolationCategory.WorkHours, "التأخر عن موعد الحضور أكثر من 15 دقيقة حتى 30 دقيقة دون إذن أو عذر مقبول، إذا ترتب عليه تعطيل عمال آخرين", new[] { P(25), P(50), P(75), D(1) }),
            ("WH-05", ViolationCategory.WorkHours, "التأخر عن موعد الحضور أكثر من 30 دقيقة حتى ساعة دون إذن أو عذر مقبول", new[] { P(25), P(50), P(75), D(1) }),
            ("WH-06", ViolationCategory.WorkHours, "التأخر عن موعد الحضور أكثر من ساعة دون إذن أو عذر مقبول (إضافة إلى حسم أجر مدة التأخير)", new[] { W, D(1), D(2), D(3) }),
            ("WH-07", ViolationCategory.WorkHours, "ترك العمل أو الانصراف قبل الموعد دون إذن أو عذر مقبول بما لا يتجاوز 15 دقيقة (إضافة إلى حسم أجر المدة)", new[] { W, P(10), P(25), D(1) }),
            ("WH-08", ViolationCategory.WorkHours, "ترك العمل أو الانصراف قبل الموعد دون إذن أو عذر مقبول بما يتجاوز 15 دقيقة (إضافة إلى حسم أجر المدة)", new[] { P(10), P(25), P(50), D(1) }),
            ("WH-09", ViolationCategory.WorkHours, "البقاء في أماكن العمل أو العودة إليها بعد انتهاء المواعيد دون إذن", new[] { W, P(10), P(25), P(50) }),
            ("WH-10", ViolationCategory.WorkHours, "الغياب دون إذن كتابي أو عذر مقبول ليوم واحد (إضافة إلى حسم أجر مدة الغياب)", new[] { D(1), D(2), D(3), D(4) }),
            ("WH-11", ViolationCategory.WorkHours, "الغياب دون إذن أو عذر مقبول من يومين إلى ستة أيام متصلة (إضافة إلى حسم أجر مدة الغياب)", new[] { D(2), D(3), D(4), FA }),
            ("WH-12", ViolationCategory.WorkHours, "الغياب دون سبب مشروع أكثر من عشرين يوماً متفرقة أو أكثر من عشرة أيام متتالية خلال السنة (المادة 80، بعد الإنذار الكتابي)", new[] { F }),

            // ---------------------------------------------------------------- work organization
            ("WO-01", ViolationCategory.WorkOrganization, "التواجد دون مبرر في غير مكان العمل المخصص للعامل أثناء وقت الدوام", new[] { P(5), P(10), P(15), P(20) }),
            ("WO-02", ViolationCategory.WorkOrganization, "استقبال زائرين في غير أمور العمل في أماكن العمل دون إذن من الإدارة", new[] { W, P(5), P(10), P(20) }),
            ("WO-03", ViolationCategory.WorkOrganization, "استعمال آلات ومعدات وأدوات المنشأة لأغراض خاصة دون إذن", new[] { W, P(10), P(25), P(50) }),
            ("WO-04", ViolationCategory.WorkOrganization, "تدخل العامل دون وجه حق في أي عمل ليس في اختصاصه أو لم يُعهد به إليه", new[] { W, P(10), P(25), P(50) }),
            ("WO-05", ViolationCategory.WorkOrganization, "الخروج أو الدخول من غير المكان المخصص لذلك", new[] { W, P(5), P(10), P(15) }),
            ("WO-06", ViolationCategory.WorkOrganization, "الإهمال في تنظيف الآلات وصيانتها أو عدم الإبلاغ عن الخلل فيها", new[] { W, P(5), P(10), P(20) }),
            ("WO-07", ViolationCategory.WorkOrganization, "عدم وضع أدوات الإصلاح والصيانة واللوازم الأخرى في الأماكن المخصصة لها بعد الانتهاء من العمل", new[] { W, P(5), P(10), P(20) }),
            ("WO-08", ViolationCategory.WorkOrganization, "التدخين في الأماكن المحظور فيها التدخين والمعلن عنها", new[] { P(25), P(50), D(1), D(2) }),
            ("WO-09", ViolationCategory.WorkOrganization, "الإهمال أو التهاون في العمل الذي قد ينشأ عنه ضرر في صحة العمال أو سلامتهم أو في المواد أو الأدوات والأجهزة", new[] { P(25), P(50), D(1), D(2) }),
            ("WO-10", ViolationCategory.WorkOrganization, "عدم اتباع التعليمات الخاصة بالسلامة والصحة المهنية والوقاية من الحوادث", new[] { P(25), P(50), D(1), D(2) }),
            ("WO-11", ViolationCategory.WorkOrganization, "النوم أثناء العمل", new[] { W, P(10), P(25), P(50) }),
            ("WO-12", ViolationCategory.WorkOrganization, "رفض التفتيش الإداري عند الانصراف", new[] { P(10), P(25), P(50), D(1) }),
            ("WO-13", ViolationCategory.WorkOrganization, "عدم تنفيذ التعليمات المشروعة الصادرة من الرؤساء بما لا يخالف العقد أو النظام", new[] { P(25), P(50), D(1), D(2) }),
            ("WO-14", ViolationCategory.WorkOrganization, "رفض الكشف الطبي عند طلب طبيب المنشأة أو رفض اتباع التعليمات الطبية أثناء العلاج", new[] { W, P(10), P(25), P(50) }),

            // ---------------------------------------------------------------- conduct
            ("CO-01", ViolationCategory.Conduct, "التشاجر مع الزملاء أو مع الغير أو إحداث مشاغبات في مكان العمل", new[] { P(25), P(50), D(1), D(2) }),
            ("CO-02", ViolationCategory.Conduct, "التمارض أو ادعاء العامل كذباً أنه أصيب أثناء العمل أو بسببه", new[] { P(50), D(1), D(2), D(3) }),
            ("CO-03", ViolationCategory.Conduct, "الإساءة أو التعدي بالقول أو الإشارة على الزملاء أو الغير أثناء العمل", new[] { P(50), D(1), D(2), D(3) }),
            ("CO-04", ViolationCategory.Conduct, "الإساءة أو التعدي بالقول أو الإشارة على صاحب العمل أو من يمثله أو المدير المسؤول", new[] { D(2), D(3), D(4), FA }),
            ("CO-05", ViolationCategory.Conduct, "الاعتداء بالضرب على صاحب العمل أو المدير المسؤول أو أحد الرؤساء أثناء العمل أو بسببه (المادة 80)", new[] { F }),
            ("CO-06", ViolationCategory.Conduct, "تقديم شهادات أو مستندات مزورة أو انتحال شخصية أو جنسية غير صحيحة (المادة 80)", new[] { F }),
            ("CO-07", ViolationCategory.Conduct, "إفشاء الأسرار الصناعية أو التجارية الخاصة بالعمل (المادة 80)", new[] { F }),
            ("CO-08", ViolationCategory.Conduct, "ارتكاب فعل مخل بالشرف أو الأمانة أو استغلال المنصب لتحقيق مكاسب شخصية (المادة 80)", new[] { F }),
            ("CO-09", ViolationCategory.Conduct, "تعمد إلحاق خسارة مادية بصاحب العمل، بشرط إبلاغ الجهات المختصة خلال 24 ساعة من العلم بالواقعة (المادة 80)", new[] { F }),
            ("CO-10", ViolationCategory.Conduct, "التحرش أو أي سلوك يخدش الحياء في بيئة العمل", new[] { D(5), FA, F }),
        };

        public static readonly (ErLetterType Type, string Name, string Subject, string Body, bool Sign)[] Templates =
        {
            (ErLetterType.InvestigationSummons, "استدعاء للتحقيق", "استدعاء للتحقيق - قضية رقم {{CaseNumber}}",
                "السيد/ة {{EmployeeName}} (الرقم الوظيفي {{EmployeeCode}})\nالمسمى الوظيفي: {{JobTitle}}\n\nتحية طيبة، وبعد:\n\nنحيطكم علماً بأنه نُسب إليكم ما يلي: {{Violation}} بتاريخ {{IncidentDate}}.\n\nوعليه نطلب حضوركم للتحقيق في الموعد: {{SessionDate}}، المكان: {{SessionLocation}}، لسماع أقوالكم وتحقيق دفاعكم. ويمكنكم تقديم ردكم الكتابي عبر النظام قبل الموعد.\n\nونود الإشارة إلى أن عدم حضوركم دون عذر مقبول يعد تنازلاً عن حقكم في سماع أقوالكم.\n\nالموارد البشرية\n{{CompanyName}}\nالتاريخ: {{Date}}",
                true),
            (ErLetterType.PenaltyNotice, "إشعار بقرار جزاء", "إشعار بقرار جزاء - {{PenaltyNumber}}",
                "السيد/ة {{EmployeeName}} (الرقم الوظيفي {{EmployeeCode}})\n\nتحية طيبة، وبعد:\n\nبعد التحقيق في القضية رقم {{CaseNumber}} بخصوص: {{Violation}} بتاريخ {{IncidentDate}}، وثبوت المخالفة، تقرر توقيع الجزاء التالي: {{Penalty}} (المرة {{Occurrence}}).\n\nيحق لكم التظلم من هذا القرار عبر النظام خلال {{AppealDays}} يوماً من تاريخ إبلاغكم به.\n\nالموارد البشرية\n{{CompanyName}}\nالتاريخ: {{Date}}",
                true),
            (ErLetterType.AttentionNotice, "لفت نظر", "لفت نظر",
                "السيد/ة {{EmployeeName}} (الرقم الوظيفي {{EmployeeCode}})\n\nتحية طيبة، وبعد:\n\nنلفت نظركم إلى ما يلي: ....\n\nونأمل منكم الالتزام بأنظمة العمل ولوائحه وتلافي تكرار ذلك مستقبلاً.\n\nالموارد البشرية\n{{CompanyName}}\nالتاريخ: {{Date}}",
                true),
            (ErLetterType.Warning, "إنذار كتابي", "إنذار كتابي",
                "السيد/ة {{EmployeeName}} (الرقم الوظيفي {{EmployeeCode}})\n\nتحية طيبة، وبعد:\n\nنوجه إليكم هذا الإنذار بسبب: {{Violation}}.\n\nوننبهكم إلى أن تكرار ذلك يعرضكم للجزاءات الأشد الواردة في لائحة تنظيم العمل.\n\nالموارد البشرية\n{{CompanyName}}\nالتاريخ: {{Date}}",
                true),
        };

        /// <summary>The penalty in words (Arabic, for the letters).</summary>
        public static string PenaltyText(PenaltyType type, decimal value) => type switch
        {
            PenaltyType.Warning => "إنذار كتابي",
            PenaltyType.WagePercent => $"حسم {value:0.##}% من أجر يوم واحد",
            PenaltyType.WageDays => $"حسم أجر {value:0.##} يوم",
            PenaltyType.Suspension => $"إيقاف عن العمل بدون أجر لمدة {value:0.##} يوم",
            PenaltyType.DenyPromotion => "الحرمان من الترقية أو العلاوة الدورية لمدة لا تتجاوز سنة",
            PenaltyType.DismissalWithAward => "الفصل من الخدمة مع مكافأة نهاية الخدمة",
            PenaltyType.DismissalWithoutAward => "الفصل من الخدمة دون مكافأة ولا إشعار ولا تعويض (المادة 80)",
            _ => type.ToString(),
        };
    }
}
