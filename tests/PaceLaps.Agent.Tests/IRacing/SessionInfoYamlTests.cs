using IRSDKSharper;
using YamlDotNet.Serialization;

namespace PaceLaps.Agent.Tests.IRacing;

/// <summary>
/// IRSDKSharper reads iRacing's session info with YamlDotNet, whose version we pin ourselves: a newer one must still
/// give the same values. Built the way IRSDKSharper builds its deserializer; the names are quoted as it quotes them.
/// </summary>
public sealed class SessionInfoYamlTests
{
    private const string Yaml = """
        ---
        WeekendInfo:
         TrackID: 353
         TrackDisplayName: Lime Rock Park
         TrackLength: 2.41 km
         LeagueID: 7700
         SubSessionID: 89997704
         AFieldThisVersionDoesNotKnow: 1
        SessionInfo:
         CurrentSessionNum: 1
         Sessions:
         - SessionNum: 0
           SessionLaps: unlimited
           SessionType: Practice
           ResultsPositions:
         - SessionNum: 1
           SessionLaps: 25
           SessionType: Race
           ResultsPositions:
           - Position: 1
             ClassPosition: 0
             CarIdx: 3
             FastestTime: 61.0412
             Incidents: 4
             ReasonOutStr: Running
        DriverInfo:
         DriverCarIdx: 3
         DriverIsAdmin: 1
         Drivers:
         - CarIdx: 3
           UserName: 'Jörg O''Neil: #7'
           CarNumber: "007"
           CarClassColor: 0xffda59
           CarIsAI: 0
         - CarIdx: 4
           UserName: 'null'
           CarNumber: "1_0"
           CarClassColor: 0x33ceff
           CarIsAI: 1
        ...
        """;

    [Fact]
    public void The_session_info_reads_as_iracing_wrote_it()
    {
        var info = new DeserializerBuilder().IgnoreUnmatchedProperties().Build().Deserialize<IRacingSdkSessionInfo>(new StringReader(Yaml));

        Assert.Equal((353, "Lime Rock Park", "2.41 km", 7700, 89997704),
            (info.WeekendInfo.TrackID, info.WeekendInfo.TrackDisplayName, info.WeekendInfo.TrackLength, info.WeekendInfo.LeagueID, info.WeekendInfo.SubSessionID));
        Assert.Equal((1, 2), (info.SessionInfo.CurrentSessionNum, info.SessionInfo.Sessions.Count));
        Assert.Equal(("unlimited", "25"), ($"{info.SessionInfo.Sessions[0].SessionLaps}", $"{info.SessionInfo.Sessions[1].SessionLaps}"));
        Assert.Null(info.SessionInfo.Sessions[0].ResultsPositions);
        var row = Assert.Single(info.SessionInfo.Sessions[1].ResultsPositions);
        Assert.Equal((1, 3, 61.0412f, 4, "Running"), (row.Position, row.CarIdx, (float)row.FastestTime, row.Incidents, row.ReasonOutStr));
        Assert.Equal((3, 1), (info.DriverInfo.DriverCarIdx, info.DriverInfo.DriverIsAdmin));
        Assert.Equal([(3, "Jörg O'Neil: #7", "007", 0), (4, "null", "1_0", 1)],
            info.DriverInfo.Drivers.Select(d => (d.CarIdx, d.UserName, d.CarNumber, d.CarIsAI)));
        Assert.Equal(["0xffda59", "0x33ceff"], info.DriverInfo.Drivers.Select(d => $"{d.CarClassColor}"));
    }
}
