namespace RotK.Engine.Tests.Board
{
    public static class TestBoards
    {
        public const string MinimalJson = @"{
  ""version"": 1,
  ""meta"": { ""image"": ""x.jpg"", ""expectedCounts"": { ""Total"": 12, ""Crown"": 1, ""Activity"": 1, ""InstantEscape"": 1, ""BonusPoints"": 1, ""Extra"": 1 }, ""countNotes"": [] },
  ""spaces"": [
    { ""id"": ""M001"", ""type"": ""Start"", ""label"": ""Gospel Road"", ""x"": 0.1, ""y"": 0.9, ""next"": [""M002""] },
    { ""id"": ""M002"", ""type"": ""Crown"", ""crown"": ""Righteousness"", ""x"": 0.2, ""y"": 0.9, ""next"": [""M003""] },
    { ""id"": ""M003"", ""type"": ""Activity"", ""x"": 0.3, ""y"": 0.9, ""next"": [""M004""] },
    { ""id"": ""M004"", ""type"": ""TemptationSidetrack"", ""x"": 0.4, ""y"": 0.9, ""next"": [""M005""], ""lane"": [""T01-1"", ""T01-2""] },
    { ""id"": ""T01-1"", ""type"": ""SidetrackLane"", ""x"": 0.4, ""y"": 0.8, ""next"": [] },
    { ""id"": ""T01-2"", ""type"": ""InstantEscape"", ""x"": 0.4, ""y"": 0.7, ""next"": [] },
    { ""id"": ""M005"", ""type"": ""BonusPoints"", ""stars"": 25, ""x"": 0.5, ""y"": 0.9, ""next"": [""M006""] },
    { ""id"": ""M006"", ""type"": ""PromotedToGlory"", ""x"": 0.6, ""y"": 0.9, ""next"": [""M007""] },
    { ""id"": ""M007"", ""type"": ""Picture"", ""label"": ""Graveyard"", ""x"": 0.7, ""y"": 0.9, ""next"": [""M008""] },
    { ""id"": ""M008"", ""type"": ""Blank"", ""x"": 0.8, ""y"": 0.9, ""next"": [""M009""] },
    { ""id"": ""M009"", ""type"": ""Gates"", ""x"": 0.85, ""y"": 0.9, ""next"": [""M010""] },
    { ""id"": ""M010"", ""type"": ""Heaven"", ""x"": 0.9, ""y"": 0.9, ""next"": [] }
  ]
}";
    }
}
