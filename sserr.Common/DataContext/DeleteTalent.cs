using Microsoft.EntityFrameworkCore;
using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Linq;

namespace sserr.Common
{
    public partial class DataContext
    {
        public string DeleteTalent(Guid id)
        {
            //count roles attached to this talent

            //this.GetParticipantDataObjectsFromRole

            using (var conn = CreateConnection())
            {
                conn.Open();
                using (var transaction = conn.BeginTransaction(IsolationLevel.Serializable))
                {
                    Guid? participantId = null;

                    Guid? contracts_id = null;
                    Guid? contracts_silo = null;

                    Guid? beneficiaries_id = null;
                    Guid? beneficiaries_silo = null;

                    Guid? representatives_id = null;
                    Guid? representatives_silo = null;

                    var talentList = new List<Guid>();

                    //get participantId, contracts id and contracts silo
                    using (var cmd = conn.CreateCommand())
                    {
                        cmd.Transaction = transaction;

                        var dotnetidParam = new MySqlParameter("@id", MySqlDbType.String);
                        dotnetidParam.Value = getGuidForMySql(id);
                        cmd.Parameters.Add(dotnetidParam);

                        cmd.CommandText = TableFields.Format(@"
                            SELECT  fParticipantId.`value` as `participantId`,
		                            fContracts.`value` as `fContracts`,
                                    fTalent.DataObjectid as `talentId`,
                                    fRepresentatives.`value` as `fRepresentatives`,
                                    fBeneficiaries.`value` as `fBeneficiaries`
                            FROM DataObjects dataObjs
                            LEFT OUTER JOIN `Fields` fParticipantId ON fParticipantId.FieldTypeid = UNHEX('<%Talent.Profile.MySql%>') and fParticipantId.DataObjectid = dataObjs.id
                            LEFT OUTER JOIN `Fields` fContracts ON fContracts.FieldTypeid = UNHEX('<%Talent.Contracts.MySql%>') and fContracts.DataObjectid = dataObjs.id
                            LEFT OUTER JOIN `Fields` fTalent ON fTalent.FieldTypeid = UNHEX('<%Talent.Profile.MySql%>') AND fTalent.`value` = fParticipantId.`value`
                            LEFT OUTER JOIN `Fields` fRepresentatives ON fRepresentatives.FieldTypeid = UNHEX('<%Talent.Representatives.MySql%>') and fRepresentatives.DataObjectid = dataObjs.id
                            LEFT OUTER JOIN `Fields` fBeneficiaries ON fBeneficiaries.FieldTypeid = UNHEX('<%Talent.Beneficiaries.MySql%>') and fBeneficiaries.DataObjectid = dataObjs.id
                            WHERE dataObjs.`id` = UNHEX( @id ) AND dataObjs.templateId = UNHEX('<%Talent.DataObjectType.MySql%>')
                            GROUP BY fTalent.DataObjectid, fParticipantId.`value`, fContracts.`value`;
                        ");

                        using (var result = cmd.ExecuteReader())
                        {
                            while (result.Read())
                            {
                                if (!result.IsDBNull(2))
                                {
                                    talentList.Add(result.GetGuid(2));
                                }

                                if (participantId == null && !result.IsDBNull(0) && Guid.TryParse(result.GetStringLoose(0), out Guid p))
                                {
                                    participantId = p;
                                }

                                if (contracts_id == null && contracts_silo == null && !result.IsDBNull(1))
                                {
                                    var kc = result.GetStringLoose(1);
                                    var usides = kc.Split('_');

                                    if (usides.Length == 2)
                                    {
                                        if (Guid.TryParse(usides[0], out Guid gSilo) && Guid.TryParse(usides[1], out Guid gId))
                                        {
                                            contracts_id = gId;
                                            contracts_silo = gSilo;
                                        }
                                    }
                                }

                                if (beneficiaries_id == null && beneficiaries_silo == null && !result.IsDBNull(3))
                                {
                                    var kc = result.GetStringLoose(3);
                                    var usides = kc.Split('_');

                                    if (usides.Length == 2)
                                    {
                                        if (Guid.TryParse(usides[0], out Guid gSilo) && Guid.TryParse(usides[1], out Guid gId))
                                        {
                                            beneficiaries_id = gId;
                                            beneficiaries_silo = gSilo;
                                        }
                                    }
                                }

                                if (representatives_id == null && representatives_silo == null && !result.IsDBNull(4))
                                {
                                    var kc = result.GetStringLoose(4);
                                    var usides = kc.Split('_');

                                    if (usides.Length == 2)
                                    {
                                        if (Guid.TryParse(usides[0], out Guid gSilo) && Guid.TryParse(usides[1], out Guid gId))
                                        {
                                            representatives_id = gId;
                                            representatives_silo = gSilo;
                                        }
                                    }
                                }
                            }
                        }
                    }


                    if (participantId.HasValue)
                    {
                        string retVal = null;

                        //contributor
                        //LEFT OUTER JOIN `Fields` fContributor ON fContributor.FieldTypeid = UNHEX('1D9E51B4420E11EABF57129D27A4875A') and fContributor.DataObjectid = dataObjs.id
                        using (var cmd = conn.CreateCommand())
                        {
                            cmd.Transaction = transaction;

                            var dotnetidParam = new MySqlParameter("@id", MySqlDbType.String);
                            dotnetidParam.Value = participantId.Value.ToString("D");
                            cmd.Parameters.Add(dotnetidParam);

                            cmd.CommandText = TableFields.Format(@"
                                    SELECT COUNT(*)
                                    FROM Fields f
                                    INNER JOIN DataObjects d ON f.DataObjectid = d.id
                                    WHERE f.FieldTypeid = UNHEX('<%AudioContributor.Contributor.MySql%>')
                                        AND f.`value` = @id
                                        AND d.`status` = 1;
                                ");

                            var cnt = Convert.ToInt32(cmd.ExecuteScalar());

                            if (cnt > 0)
                            {
                                return "Audio Contributors exist for this talent.";
                            }
                        }

                        //splits
                        //LEFT OUTER JOIN `Fields` fParticipantId ON fParticipantId.FieldTypeid = UNHEX('62A6B1364EA311EABF57129D27A4875A') and fParticipantId.DataObjectid = dataObjs.id
                        using (var cmd = conn.CreateCommand())
                        {
                            cmd.Transaction = transaction;

                            var dotnetidParam = new MySqlParameter("@id", MySqlDbType.String);
                            dotnetidParam.Value = participantId.Value.ToString("D");
                            cmd.Parameters.Add(dotnetidParam);

                            cmd.CommandText = TableFields.Format(@"
                                    SELECT COUNT(*)
                                    FROM Fields f
                                    INNER JOIN DataObjects d ON f.DataObjectid = d.id
                                    WHERE f.FieldTypeid = UNHEX('<%AudioSplit.ParticipantId.MySql%>')
                                        AND f.`value` = @id
                                        AND d.`status` = 1;
                                ");

                            var cnt = Convert.ToInt32(cmd.ExecuteScalar());

                            if (cnt > 0)
                            {
                                return "Audio Splits exist for this talent.";
                            }
                        }

                        //participant_container
                        //LEFT OUTER JOIN `Fields` fParticipant ON fParticipant.FieldTypeid = UNHEX('EED27E7A8758524FB031846290EC4981') and fParticipant.DataObjectid = dataObjs.id
                        using (var cmd = conn.CreateCommand())
                        {
                            cmd.Transaction = transaction;

                            var dotnetidParam = new MySqlParameter("@id", MySqlDbType.String);
                            dotnetidParam.Value = participantId.Value.ToString("D");
                            cmd.Parameters.Add(dotnetidParam);

                            cmd.CommandText = TableFields.Format(@"
                                    SELECT COUNT(*)
                                    FROM Fields f
                                    INNER JOIN DataObjects d ON f.DataObjectid = d.id
                                    WHERE f.FieldTypeid = UNHEX('<%ParticipantContainer.Participant.MySql%>')
                                        AND f.`value` = @id
                                        AND d.`status` = 1;
                                ");

                            var cnt = Convert.ToInt32(cmd.ExecuteScalar());

                            if (cnt > 0)
                            {
                                return "Participant Containers exist for this talent.";
                            }
                        }

                        //delete contracts
                        if (retVal == null && contracts_id.HasValue && contracts_silo.HasValue)
                        {
                            retVal = DeleteDataObjectCollection(conn, transaction, contracts_silo.Value, contracts_id.Value, false);
                        }

                        if (retVal == null && beneficiaries_id.HasValue && beneficiaries_silo.HasValue)
                        {
                            retVal = DeleteDataObjectCollection(conn, transaction, beneficiaries_silo.Value, beneficiaries_id.Value, false);
                        }

                        if (retVal == null && representatives_id.HasValue && representatives_silo.HasValue)
                        {
                            retVal = DeleteDataObjectCollection(conn, transaction, representatives_silo.Value, representatives_id.Value, false);
                        }

                        //delete participant
                        if (retVal == null)
                        {
                            retVal = DeleteDataObject(conn, transaction, participantId.Value, false);
                        }

                        foreach (var talent in talentList)
                        {
                            if (retVal == null)
                            {
                                retVal = DeleteDataObject(conn, transaction, talent, false);
                            }
                        }

                        if (retVal == null)
                        {
                            transaction.Commit();
                        }
                        else
                        {
                            transaction.Rollback();
                        }

                        return retVal;
                    }
                    else
                    {
                        return "Unable to find participant id in talent record";
                    }
                }
            }
        }

        public List<DeletionResult> DeleteTalents(List<Guid> ids)
        {
            var results = new List<DeletionResult>();

            using (var conn = CreateConnection())
            {
                conn.Open();

                using (var transaction = conn.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        // Retrieve all related data in one go for the provided ids
                        var talentData = new List<(Guid talentId, Guid? participantId, Guid? contractsId, Guid? contractsSilo, Guid? beneficiariesId, Guid? beneficiariesSilo, Guid? representativesId, Guid? representativesSilo)>();

                        using (var cmd = conn.CreateCommand())
                        {
                            cmd.Transaction = transaction;

                            string idsInClause = string.Join(",", ids.Select(id => $"UNHEX('{id:N}')"));
                            cmd.CommandText = TableFields.Format($@"
                                SELECT 
                                    fTalent.DataObjectid AS talentId,
                                    fParticipantId.`value` AS participantId,
                                    fContracts.`value` AS contractsId,
                                    fRepresentatives.`value` AS representativesId,
                                    fBeneficiaries.`value` AS beneficiariesId
                                FROM DataObjects dataObjs
                                LEFT JOIN `Fields` fParticipantId ON fParticipantId.FieldTypeid = UNHEX('<%Talent.Profile.MySql%>') AND fParticipantId.DataObjectid = dataObjs.id
                                LEFT JOIN `Fields` fContracts ON fContracts.FieldTypeid = UNHEX('<%Talent.Contracts.MySql%>') AND fContracts.DataObjectid = dataObjs.id
                                LEFT JOIN `Fields` fTalent ON fTalent.FieldTypeid = UNHEX('<%Talent.Profile.MySql%>') AND fTalent.`value` = fParticipantId.`value`
                                LEFT JOIN `Fields` fRepresentatives ON fRepresentatives.FieldTypeid = UNHEX('<%Talent.Representatives.MySql%>') AND fRepresentatives.DataObjectid = dataObjs.id
                                LEFT JOIN `Fields` fBeneficiaries ON fBeneficiaries.FieldTypeid = UNHEX('<%Talent.Beneficiaries.MySql%>') AND fBeneficiaries.DataObjectid = dataObjs.id
                                WHERE dataObjs.`id` IN ({idsInClause})
                                GROUP BY fTalent.DataObjectid, fParticipantId.`value`, fContracts.`value`;
                            ");

                            using (var reader = cmd.ExecuteReader())
                            {
                                while (reader.Read())
                                {
                                    Guid talentId = reader.GetGuid(0);
                                    Guid? participantId = reader.IsDBNull(1) ? (Guid?)null : reader.GetGuid(1);
                                    Guid? contractsId = parseGuid(reader, 2);
                                    Guid? contractsSilo = parseSilo(reader, 2);
                                    Guid? beneficiariesId = parseGuid(reader, 3);
                                    Guid? beneficiariesSilo = parseSilo(reader, 3);
                                    Guid? representativesId = parseGuid(reader, 4);
                                    Guid? representativesSilo = parseSilo(reader, 4);

                                    talentData.Add((talentId, participantId, contractsId, contractsSilo, beneficiariesId, beneficiariesSilo, representativesId, representativesSilo));
                                }
                            }
                        }

                        // Process each talent and perform deletions
                        foreach (var talent in talentData)
                        {
                            var result = processTalentDeletion(conn, transaction, talent);
                            results.Add(result);
                        }

                        transaction.Commit();
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }

            return results;
        }

        private DeletionResult processTalentDeletion(
            DbConnection conn,
            DbTransaction transaction,
            (Guid talentId, Guid? participantId, Guid? contractsId, Guid? contractsSilo, Guid? beneficiariesId, Guid? beneficiariesSilo, Guid? representativesId, Guid? representativesSilo) talent)
        {
            // Skip deletion if participant has audio contributors, splits, or containers
            if (HasDependentEntities(conn, transaction, talent.participantId))
            {
                return new DeletionResult
                {
                    Id = talent.talentId,
                    Success = false,
                    Message = "Dependent entities exist (Audio Contributors, Splits, or Segment Participants)"
                };
            }

            string retValue = null;

            // Delete contracts, beneficiaries, representatives, participant, and talent records
            if (talent.contractsId.HasValue && talent.contractsSilo.HasValue)
                retValue = $"Error deleting beneficiaries {DeleteDataObjectCollection(conn, transaction, talent.contractsSilo.Value, talent.contractsId.Value, false)}";

            if (retValue == null && talent.beneficiariesId.HasValue && talent.beneficiariesSilo.HasValue)
                retValue = $"Error deleting beneficiaries {DeleteDataObjectCollection(conn, transaction, talent.beneficiariesSilo.Value, talent.beneficiariesId.Value, false)}";

            if (retValue == null && talent.representativesId.HasValue && talent.representativesSilo.HasValue)
                retValue = $"Error deleting representatives {DeleteDataObjectCollection(conn, transaction, talent.representativesSilo.Value, talent.representativesId.Value, false)}";

            if (retValue == null && talent.participantId.HasValue)
                retValue = $"Error deleting participant {DeleteDataObject(conn, transaction, talent.participantId.Value, false)}";

            if (retValue == null)
                retValue = $"Error deleting talent {DeleteDataObject(conn, transaction, talent.talentId, false)}";

            if (retValue == null)
            {
                return new DeletionResult
                {
                    Id = talent.talentId,
                    Success = true,
                    Message = ""
                };
            }
            else
            {
                return new DeletionResult
                {
                    Id = talent.talentId,
                    Success = false,
                    Message = retValue
                };
            }
        }

        private bool HasDependentEntities(DbConnection conn, DbTransaction transaction, Guid? participantId)
        {
            if (!participantId.HasValue)
                return false;

            using (var cmd = conn.CreateCommand())
            {
                cmd.Transaction = transaction;

                var idParam = new MySqlParameter("@id", MySqlDbType.String) { Value = participantId.Value.ToString("D") };
                cmd.Parameters.Add(idParam);

                cmd.CommandText = @"
                    SELECT COUNT(*)
                    FROM Fields f
                    INNER JOIN DataObjects d ON f.DataObjectid = d.id
                    WHERE f.FieldTypeid IN (
                        UNHEX('<%AudioContributor.Contributor.MySql%>'),
                        UNHEX('<%AudioSplit.ParticipantId.MySql%>'),
                        UNHEX('<%ParticipantContainer.Participant.MySql%>')
                    )
                    AND f.`value` = @id
                    AND d.`status` = 1;
                ";

                return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
            }
        }

        private Guid? parseGuid(IDataReader reader, int index)
        {
            return reader.IsDBNull(index) ? (Guid?)null : Guid.Parse(reader.GetStringLoose(index).Split('_')[1]);
        }

        private Guid? parseSilo(IDataReader reader, int index)
        {
            return reader.IsDBNull(index) ? (Guid?)null : Guid.Parse(reader.GetStringLoose(index).Split('_')[0]);
        }
    }
}
