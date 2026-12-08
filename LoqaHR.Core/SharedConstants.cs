namespace LoqaHR.Core
{
    public static class SharedConstants
    {
        public static class SettingsKey
        {
            public static class TwilioKey
            {
                public const string Status = "twiliostatus";

                public const string FromNumber = "twiliofromnumber";

                public const string AccountSid = "twiliosid";

                public const string AuthToken = "twilioauthtoken";
            }

            public const string CountryPhoneCode = "countryphonecode";

            public const string CountryCode = "countrycode";

            public const string Currency = "currencypref";

            public const string CurrencySymbol = "currencysymbol";

            public const string OfflineCheckTimeType = "offlinechecktimetype";

            public const string DistanceUnit = "distanceunit";

            public const string OfflineCheckTime = "offlinechecktime";

            public const string IsDemoMode = "isdemomode";

            public const string Version = "appversion";

            public static class MobileAppSettings
            {
                public const string MobileAppVersion = "mobileappversion";

                public const string LocationUpdateIntervalType = "mobilelocationupdateintervaltype";

                public const string LocationUpdateInterval = "mobilelocationupdateinterval";

                public const string PrivacyPolicyLink = "privacypolicylink";

            }
        }
    }
}
