using HotelCRM.DAL.Sqlite;
using HotelCRM.Domain.Campaigns;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Customers;
using Microsoft.Data.Sqlite;

namespace HotelCRM.DAL.Repositories;

/// <summary>
/// Reads and writes care campaigns and their target lists. A saved campaign is rebuilt with
/// <see cref="Campaign.Restore"/> and <see cref="CampaignTarget.Restore"/>, so its list comes back exactly as stored.
/// </summary>
public sealed class CampaignRepository : ICampaignRepository
{
    // COUNT(column) skips NULLs: COUNT(t.CustomerId) is 0 for a campaign with no row in the LEFT JOIN, and
    // COUNT(t.Response) counts only the targets that answered.
    private const string SelectRows = """
        SELECT k.Id, k.Name, k.SegmentCode, k.StartDate, k.EndDate,
               COUNT(t.CustomerId) AS TargetCount, COUNT(t.Response) AS ResponseCount
        FROM campaigns k
        LEFT JOIN campaign_targets t ON t.CampaignId = k.Id
        GROUP BY k.Id
        ORDER BY k.StartDate DESC, k.Id DESC;
        """;

    // R4. Comparisons give 1 or 0 in SQLite, so SUM(t.Response = $interested) counts the Interested answers; a NULL
    // answer gives NULL, which SUM skips. TOTAL instead of SUM returns 0, not NULL, for a campaign with no target.
    private const string SelectReport = """
        SELECT k.Id, k.Name, k.SegmentCode, k.StartDate, k.EndDate,
               COUNT(t.CustomerId) AS TargetCount, COUNT(t.Response) AS ResponseCount,
               CAST(TOTAL(t.Response = $interested) AS INTEGER) AS InterestedCount,
               CAST(TOTAL(t.Response = $booked) AS INTEGER) AS BookedCount
        FROM campaigns k
        LEFT JOIN campaign_targets t ON t.CampaignId = k.Id
        WHERE ($from IS NULL OR k.StartDate >= $from) AND ($to IS NULL OR k.StartDate <= $to)
        GROUP BY k.Id
        ORDER BY k.StartDate DESC, k.Id DESC;
        """;

    private const string SelectCampaign = """
        SELECT Id, Name, SegmentCode, Offer, StartDate, EndDate, CreatedById, CreatedAt
        FROM campaigns
        WHERE Id = $id;
        """;

    private const string SelectTargets = """
        SELECT CustomerId, Channel, SentAt, Response, RespondedAt, RecordedById
        FROM campaign_targets
        WHERE CampaignId = $campaignId
        ORDER BY CustomerId;
        """;

    private const string SelectTargetRows = """
        SELECT t.CustomerId, c.FullName AS CustomerName, c.Phone, t.Channel, t.SentAt, t.Response, t.RespondedAt,
               t.RecordedById
        FROM campaign_targets t
        JOIN customers c ON c.Id = t.CustomerId
        WHERE t.CampaignId = $campaignId
        ORDER BY c.FullName, t.CustomerId;
        """;

    private const string InsertCampaign = """
        INSERT INTO campaigns (Name, SegmentCode, Offer, StartDate, EndDate, CreatedById, CreatedAt)
        VALUES ($name, $segmentCode, $offer, $startDate, $endDate, $createdById, $createdAt)
        RETURNING Id;
        """;

    private const string InsertTarget = """
        INSERT INTO campaign_targets (CampaignId, CustomerId, Channel, SentAt, Response, RespondedAt, RecordedById)
        VALUES ($campaignId, $customerId, $channel, $sentAt, $response, $respondedAt, $recordedById);
        """;

    private const string UpdateResponse = """
        UPDATE campaign_targets
        SET Response = $response, RespondedAt = $respondedAt, RecordedById = $recordedById
        WHERE CampaignId = $campaignId AND CustomerId = $customerId;
        """;

    private readonly UnitOfWork _unitOfWork;

    /// <summary>Creates the repository on the request's unit of work.</summary>
    public CampaignRepository(UnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public IReadOnlyList<CampaignRow> GetAll()
    {
        using SqliteCommand command = _unitOfWork.CreateCommand(SelectRows);
        try
        {
            var rows = new List<CampaignRow>();
            using SqliteDataReader reader = command.ExecuteReader();
            while (reader.Read())
            {
                rows.Add(new CampaignRow(
                    reader.GetInt32("Id"),
                    reader.GetString("Name"),
                    reader.GetString("SegmentCode"),
                    reader.GetDate("StartDate"),
                    reader.GetDate("EndDate"),
                    reader.GetInt32("TargetCount"),
                    reader.GetInt32("ResponseCount")));
            }

            return rows;
        }
        catch (SqliteException exception)
        {
            throw new DataAccessException("Không đọc được danh sách chương trình chăm sóc.", exception);
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<CampaignReportRow> GetReport(DateTime? from, DateTime? to)
    {
        using SqliteCommand command = _unitOfWork.CreateCommand(SelectReport);
        command.AddParameter("$interested", nameof(CampaignResponse.Interested));
        command.AddParameter("$booked", nameof(CampaignResponse.Booked));
        command.AddDateParameter("$from", from);
        command.AddDateParameter("$to", to);
        try
        {
            var rows = new List<CampaignReportRow>();
            using SqliteDataReader reader = command.ExecuteReader();
            while (reader.Read())
            {
                rows.Add(new CampaignReportRow(
                    reader.GetInt32("Id"),
                    reader.GetString("Name"),
                    reader.GetString("SegmentCode"),
                    reader.GetDate("StartDate"),
                    reader.GetDate("EndDate"),
                    reader.GetInt32("TargetCount"),
                    reader.GetInt32("ResponseCount"),
                    reader.GetInt32("InterestedCount"),
                    reader.GetInt32("BookedCount")));
            }

            return rows;
        }
        catch (SqliteException exception)
        {
            throw new DataAccessException("Không lập được báo cáo hiệu quả chương trình chăm sóc.", exception);
        }
    }

    /// <inheritdoc />
    public Campaign? FindById(int id)
    {
        // Two short statements, the campaign then its list; never one per target.
        using SqliteCommand campaignCommand = _unitOfWork.CreateCommand(SelectCampaign);
        campaignCommand.AddParameter("$id", id);
        using SqliteCommand targetCommand = _unitOfWork.CreateCommand(SelectTargets);
        targetCommand.AddParameter("$campaignId", id);
        try
        {
            var targets = new List<CampaignTarget>();
            using (SqliteDataReader reader = targetCommand.ExecuteReader())
            {
                while (reader.Read())
                {
                    targets.Add(CampaignTarget.Restore(
                        reader.GetInt32("CustomerId"),
                        Enum.Parse<ContactChannel>(reader.GetString("Channel")),
                        reader.GetDateTime("SentAt"),
                        ReadResponse(reader),
                        reader.GetNullableDateTime("RespondedAt"),
                        reader.GetNullableInt32("RecordedById")));
                }
            }

            using SqliteDataReader campaignReader = campaignCommand.ExecuteReader();
            if (!campaignReader.Read())
            {
                return null;
            }

            return Campaign.Restore(
                campaignReader.GetInt32("Id"),
                campaignReader.GetString("Name"),
                campaignReader.GetString("SegmentCode"),
                campaignReader.GetString("Offer"),
                campaignReader.GetDate("StartDate"),
                campaignReader.GetDate("EndDate"),
                campaignReader.GetInt32("CreatedById"),
                campaignReader.GetDateTime("CreatedAt"),
                targets);
        }
        catch (SqliteException exception)
        {
            throw new DataAccessException($"Không đọc được chương trình chăm sóc {id}.", exception);
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<CampaignTargetRow> GetTargets(int campaignId)
    {
        using SqliteCommand command = _unitOfWork.CreateCommand(SelectTargetRows);
        command.AddParameter("$campaignId", campaignId);
        try
        {
            var rows = new List<CampaignTargetRow>();
            using SqliteDataReader reader = command.ExecuteReader();
            while (reader.Read())
            {
                rows.Add(new CampaignTargetRow(
                    reader.GetInt32("CustomerId"),
                    reader.GetString("CustomerName"),
                    reader.GetString("Phone"),
                    Enum.Parse<ContactChannel>(reader.GetString("Channel")),
                    reader.GetDateTime("SentAt"),
                    ReadResponse(reader),
                    reader.GetNullableDateTime("RespondedAt"),
                    reader.GetNullableInt32("RecordedById")));
            }

            return rows;
        }
        catch (SqliteException exception)
        {
            throw new DataAccessException($"Không đọc được danh sách khách của chương trình {campaignId}.", exception);
        }
    }

    /// <inheritdoc />
    public int Add(Campaign campaign)
    {
        // The campaign and its list in one Execute: alone it commits both or neither; inside the service's
        // transaction it joins it. A campaign is never left without the customers it was created for.
        return _unitOfWork.Execute(() =>
        {
            int id = InsertCampaignRow(campaign);
            foreach (CampaignTarget target in campaign.Targets)
            {
                InsertTargetRow(id, target);
            }

            return id;
        });
    }

    /// <inheritdoc />
    public void SaveResponse(int campaignId, CampaignTarget target)
    {
        using SqliteCommand command = _unitOfWork.CreateCommand(UpdateResponse);
        command.AddParameter("$campaignId", campaignId);
        command.AddParameter("$customerId", target.CustomerId);
        command.AddParameter("$response", target.Response?.ToString());
        command.AddParameter("$respondedAt", target.RespondedAt);
        command.AddParameter("$recordedById", target.RecordedById);
        try
        {
            command.ExecuteNonQuery();
        }
        catch (SqliteException exception)
        {
            throw new DataAccessException(
                $"Không lưu được phản hồi của khách {target.CustomerId} trong chương trình {campaignId}.", exception);
        }
    }

    /// <inheritdoc />
    public bool IsTargetOfAny(int customerId)
    {
        using SqliteCommand command = _unitOfWork.CreateCommand(
            "SELECT EXISTS (SELECT 1 FROM campaign_targets WHERE CustomerId = $customerId);");
        command.AddParameter("$customerId", customerId);
        try
        {
            return Convert.ToInt32(command.ExecuteScalar()) == 1;
        }
        catch (SqliteException exception)
        {
            throw new DataAccessException("Không đọc được danh sách khách của các chương trình chăm sóc.", exception);
        }
    }

    private int InsertCampaignRow(Campaign campaign)
    {
        using SqliteCommand command = _unitOfWork.CreateCommand(InsertCampaign);
        command.AddParameter("$name", campaign.Name);
        command.AddParameter("$segmentCode", campaign.SegmentCode);
        command.AddParameter("$offer", campaign.Offer);
        command.AddDateParameter("$startDate", campaign.StartDate);
        command.AddDateParameter("$endDate", campaign.EndDate);
        command.AddParameter("$createdById", campaign.CreatedById);
        command.AddParameter("$createdAt", campaign.CreatedAt);
        try
        {
            return Convert.ToInt32(command.ExecuteScalar());
        }
        catch (SqliteException exception)
        {
            throw new DataAccessException($"Không lưu được chương trình chăm sóc \"{campaign.Name}\".", exception);
        }
    }

    private void InsertTargetRow(int campaignId, CampaignTarget target)
    {
        using SqliteCommand command = _unitOfWork.CreateCommand(InsertTarget);
        command.AddParameter("$campaignId", campaignId);
        command.AddParameter("$customerId", target.CustomerId);
        command.AddParameter("$channel", target.Channel.ToString());
        command.AddParameter("$sentAt", target.SentAt);
        command.AddParameter("$response", target.Response?.ToString());
        command.AddParameter("$respondedAt", target.RespondedAt);
        command.AddParameter("$recordedById", target.RecordedById);
        try
        {
            command.ExecuteNonQuery();
        }
        catch (SqliteException exception)
        {
            throw new DataAccessException(
                $"Không lưu được khách {target.CustomerId} vào chương trình chăm sóc.", exception);
        }
    }

    private static CampaignResponse? ReadResponse(SqliteDataReader reader)
    {
        return reader.GetNullableString("Response") is { } text ? Enum.Parse<CampaignResponse>(text) : null;
    }
}
