using Microsoft.EntityFrameworkCore;
using MySql.Data.MySqlClient;
using System;
using System.Data;
using System.Linq;

namespace sserr.Common
{
    public partial class DataContext
    {
        public void UpdateTalentProfileDataObject(DataObject profile, string userName)
        {
            using (var conn = CreateConnection())
            {
                conn.Open();
                using (var transaction = conn.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        using (var cmd = conn.CreateCommand())
                        {
                            cmd.Transaction = transaction;

                            var firstName = profile.fields.FirstOrDefault(e => e.FieldType.key == "firstName").value;
                            var lastName = profile.fields.FirstOrDefault(e => e.FieldType.key == "lastName").value;
                            var middleName = profile.fields.FirstOrDefault(e => e.FieldType.key == "middleInitial").value;
                            var fullName = getFullname(firstName, middleName, lastName);
                            var friendlyName = getFullname(firstName, null, lastName);

                            AddParam(cmd, "userName", MySqlDbType.String, userName);
                            AddParam(cmd, "profileId", MySqlDbType.String, profile.id.ToString("D"));
                            AddParam(cmd, "middleInitialId", MySqlDbType.String, middleName);
                            AddParam(cmd, "firstNameId", MySqlDbType.String, firstName);
                            AddParam(cmd, "lastNameId", MySqlDbType.String, lastName);
                            AddParam(cmd, "fullNameId", MySqlDbType.String, fullName);
                            AddParam(cmd, "status", MySqlDbType.String, profile.fields.FirstOrDefault(e => e.FieldType.key == "status").value);
                            AddParam(cmd, "ipiCae", MySqlDbType.String, profile.fields.FirstOrDefault(e => e.FieldType.key == "ipiCae").value);
                            AddParam(cmd, "street1", MySqlDbType.String, profile.fields.FirstOrDefault(e => e.FieldType.key == "street1").value);
                            AddParam(cmd, "street2", MySqlDbType.String, profile.fields.FirstOrDefault(e => e.FieldType.key == "street2").value);
                            AddParam(cmd, "street3", MySqlDbType.String, profile.fields.FirstOrDefault(e => e.FieldType.key == "street3").value);
                            AddParam(cmd, "city", MySqlDbType.String, profile.fields.FirstOrDefault(e => e.FieldType.key == "city").value);
                            AddParam(cmd, "state", MySqlDbType.String, profile.fields.FirstOrDefault(e => e.FieldType.key == "state").value);
                            AddParam(cmd, "zip", MySqlDbType.String, profile.fields.FirstOrDefault(e => e.FieldType.key == "zip").value);
                            AddParam(cmd, "country", MySqlDbType.String, profile.fields.FirstOrDefault(e => e.FieldType.key == "country").value);
                            AddParam(cmd, "loanoutEIN", MySqlDbType.String, profile.fields.FirstOrDefault(e => e.FieldType.key == "loanoutEIN").value);
                            AddParam(cmd, "loanoutEmail", MySqlDbType.String, profile.fields.FirstOrDefault(e => e.FieldType.key == "loanoutEmail").value);
                            AddParam(cmd, "loanoutCompany", MySqlDbType.String, profile.fields.FirstOrDefault(e => e.FieldType.key == "loanoutCompany").value);
                            AddParam(cmd, "loanoutContact", MySqlDbType.String, profile.fields.FirstOrDefault(e => e.FieldType.key == "loanoutContact").value);
                            AddParam(cmd, "loanoutPhone", MySqlDbType.String, profile.fields.FirstOrDefault(e => e.FieldType.key == "loanoutPhone").value);
                            AddParam(cmd, "notes", MySqlDbType.String, profile.fields.FirstOrDefault(e => e.FieldType.key == "notes").value);
                            AddParam(cmd, "pension", MySqlDbType.String, profile.fields.FirstOrDefault(e => e.FieldType.key == "pension").value);
                            AddParam(cmd, "aka", MySqlDbType.String, profile.fields.FirstOrDefault(e => e.FieldType.key == "aka").value);
                            AddParam(cmd, "aliasFName", MySqlDbType.String, profile.fields.FirstOrDefault(e => e.FieldType.key == "aliasFName").value);
                            AddParam(cmd, "aliasLName", MySqlDbType.String, profile.fields.FirstOrDefault(e => e.FieldType.key == "aliasLName").value);
                            AddParam(cmd, "email", MySqlDbType.String, profile.fields.FirstOrDefault(e => e.FieldType.key == "email").value);
                            AddParam(cmd, "hireDate", MySqlDbType.String, profile.fields.FirstOrDefault(e => e.FieldType.key == "hireDate").value);
                            AddParam(cmd, "hireType", MySqlDbType.String, profile.fields.FirstOrDefault(e => e.FieldType.key == "hireType").value);
                            AddParam(cmd, "phone", MySqlDbType.String, profile.fields.FirstOrDefault(e => e.FieldType.key == "phone").value);
                            AddParam(cmd, "hasLoanoutAddress", MySqlDbType.String, profile.fields.FirstOrDefault(e => e.FieldType.key == "hasLoanoutAddress").value);
                            AddParam(cmd, "isMinor", MySqlDbType.String, profile.fields.FirstOrDefault(e => e.FieldType.key == "isMinor").value);
                            AddParam(cmd, "locked", MySqlDbType.String, profile.fields.FirstOrDefault(e => e.FieldType.key == "locked").value);
                            AddParam(cmd, "profileDataObjectId", MySqlDbType.String, getGuidForMySql(profile.id));
                            AddParam(cmd, "legalNotes", MySqlDbType.String, profile.fields.FirstOrDefault(e => e.FieldType.key == "legalNotes").value);
                            AddParam(cmd, "isStaff", MySqlDbType.String, profile.fields.FirstOrDefault(e => e.FieldType.key == "isStaff").value);
                            AddParam(cmd, "friendlyName", MySqlDbType.String, friendlyName);

                            var profileFieldIdParam = "profileId";
                            var profileDataObjectIdParam = "profileDataObjectId";
                            var cmdText = createTouchDataObjectSql("userName", TableFields.Talent.Profile.MySql, profileFieldIdParam);

                            //TALENT
                            cmdText += createUpdateProfileFieldSql("aka", TableFields.Talent.Aka.MySql, TableFields.Talent.Profile.MySql, profileFieldIdParam);
                            cmdText += createUpdateProfileFieldSql("aliasFName", TableFields.Talent.AliasFName.MySql, TableFields.Talent.Profile.MySql, profileFieldIdParam);
                            cmdText += createUpdateProfileFieldSql("aliasLName", TableFields.Talent.AliasLName.MySql, TableFields.Talent.Profile.MySql, profileFieldIdParam);
                            cmdText += createUpdateProfileFieldSql("email", TableFields.Talent.Email.MySql, TableFields.Talent.Profile.MySql, profileFieldIdParam);
                            cmdText += createUpdateProfileFieldSql("firstNameId", TableFields.Talent.Fname.MySql, TableFields.Talent.Profile.MySql, profileFieldIdParam);
                            cmdText += createUpdateProfileFieldSql("hireDate", TableFields.Talent.HireDate.MySql, TableFields.Talent.Profile.MySql, profileFieldIdParam);
                            cmdText += createUpdateProfileFieldSql("hireType", TableFields.Talent.HireType.MySql, TableFields.Talent.Profile.MySql, profileFieldIdParam);
                            cmdText += createUpdateProfileFieldSql("ipiCae", TableFields.Talent.IpiCae.MySql, TableFields.Talent.Profile.MySql, profileFieldIdParam);
                            cmdText += createUpdateProfileFieldSql("lastNameId", TableFields.Talent.Lname.MySql, TableFields.Talent.Profile.MySql, profileFieldIdParam);
                            cmdText += createUpdateProfileFieldSql("middleInitialId", TableFields.Talent.MiddleInitial.MySql, TableFields.Talent.Profile.MySql, profileFieldIdParam);
                            cmdText += createUpdateProfileFieldSql("fullNameId", TableFields.Talent.Name.MySql, TableFields.Talent.Profile.MySql, profileFieldIdParam);
                            cmdText += createUpdateProfileFieldSql("phone", TableFields.Talent.Phone.MySql, TableFields.Talent.Profile.MySql, profileFieldIdParam);
                            cmdText += createUpdateProfileFieldSql("status", TableFields.Talent.Status.MySql, TableFields.Talent.Profile.MySql, profileFieldIdParam);
                            cmdText += createUpdateProfileFieldSql("friendlyName", TableFields.Talent.FriendlyName.MySql, TableFields.Talent.Profile.MySql, profileFieldIdParam);

                            //PARTICIPANT
                            cmdText += createUpdateFieldSql("aka", profileDataObjectIdParam, TableFields.Participant.Aka.MySql);
                            cmdText += createUpdateFieldSql("aliasFName", profileDataObjectIdParam, TableFields.Participant.AliasFName.MySql);
                            cmdText += createUpdateFieldSql("aliasLName", profileDataObjectIdParam, TableFields.Participant.AliasLName.MySql);
                            cmdText += createUpdateFieldSql("email", profileDataObjectIdParam, TableFields.Participant.Email.MySql);
                            cmdText += createUpdateFieldSql("firstNameId", profileDataObjectIdParam, TableFields.Participant.FirstName.MySql);
                            cmdText += createUpdateFieldSql("fullNameId", profileDataObjectIdParam, TableFields.Participant.FullName.MySql);
                            cmdText += createUpdateFieldSql("hireDate", profileDataObjectIdParam, TableFields.Participant.HireDate.MySql);
                            cmdText += createUpdateFieldSql("hireType", profileDataObjectIdParam, TableFields.Participant.HireType.MySql);
                            cmdText += createUpdateFieldSql("ipiCae", profileDataObjectIdParam, TableFields.Participant.IpiCae.MySql);
                            cmdText += createUpdateFieldSql("lastNameId", profileDataObjectIdParam, TableFields.Participant.LastName.MySql);
                            cmdText += createUpdateFieldSql("middleInitialId", profileDataObjectIdParam, TableFields.Participant.MiddleInitial.MySql);
                            cmdText += createUpdateFieldSql("phone", profileDataObjectIdParam, TableFields.Participant.Phone.MySql);
                            cmdText += createUpdateFieldSql("status", profileDataObjectIdParam, TableFields.Participant.Status.MySql);
                            cmdText += createUpdateFieldSql("street1", profileDataObjectIdParam, TableFields.Participant.Street1.MySql);
                            cmdText += createUpdateFieldSql("street2", profileDataObjectIdParam, TableFields.Participant.Street2.MySql);
                            cmdText += createUpdateFieldSql("street3", profileDataObjectIdParam, TableFields.Participant.Street3.MySql);
                            cmdText += createUpdateFieldSql("city", profileDataObjectIdParam, TableFields.Participant.City.MySql);
                            cmdText += createUpdateFieldSql("state", profileDataObjectIdParam, TableFields.Participant.State.MySql);
                            cmdText += createUpdateFieldSql("zip", profileDataObjectIdParam, TableFields.Participant.Zip.MySql);
                            cmdText += createUpdateFieldSql("country", profileDataObjectIdParam, TableFields.Participant.Country.MySql);
                            cmdText += createUpdateFieldSql("loanoutEIN", profileDataObjectIdParam, TableFields.Participant.LoanoutEIN.MySql);
                            cmdText += createUpdateFieldSql("loanoutEmail", profileDataObjectIdParam, TableFields.Participant.LoanoutEmail.MySql);
                            cmdText += createUpdateFieldSql("loanoutCompany", profileDataObjectIdParam, TableFields.Participant.LoanoutCompany.MySql);
                            cmdText += createUpdateFieldSql("loanoutContact", profileDataObjectIdParam, TableFields.Participant.LoanoutContact.MySql);
                            cmdText += createUpdateFieldSql("loanoutPhone", profileDataObjectIdParam, TableFields.Participant.LoanoutPhone.MySql);
                            cmdText += createUpdateFieldSql("notes", profileDataObjectIdParam, TableFields.Participant.Notes.MySql);
                            cmdText += createUpdateFieldSql("pension", profileDataObjectIdParam, TableFields.Participant.Pension.MySql);
                            cmdText += createUpdateFieldSql("hasLoanoutAddress", profileDataObjectIdParam, TableFields.Participant.HasLoanoutAddress.MySql);
                            cmdText += createUpdateFieldSql("isMinor", profileDataObjectIdParam, TableFields.Participant.IsMinor.MySql);
                            cmdText += createUpdateFieldSql("locked", profileDataObjectIdParam, TableFields.Participant.Locked.MySql);
                            cmdText += createUpdateFieldSql("legalNotes", profileDataObjectIdParam, TableFields.Participant.LegalNotes.MySql);
                            cmdText += createUpdateFieldSql("isStaff", profileDataObjectIdParam, TableFields.Participant.IsStaff.MySql);
                            cmdText += createUpdateFieldSql("friendlyName", profileDataObjectIdParam, TableFields.Participant.FriendlyName.MySql);

                            cmd.CommandText = cmdText;

                            cmd.ExecuteNonQuery();
                        }

                        transaction.Commit();
                    }
                    catch (Exception ex)
                    {
                        //log exception
                        transaction.Rollback();
                        throw ex;
                    }
                }
            }
        }

        private string createTouchDataObjectSql(string modifiedByParam, string fieldTypeId, string valueParam)
        {
            return string.Format(@"

                    UPDATE DataObjects
                    SET Modified = utc_timestamp(), ModifiedBy = @{0}
                    WHERE id IN (
                            SELECT DataObjectid
                            FROM Fields
                            WHERE FieldTypeid = UNHEX('{1}')
                            AND `value` = @{2}
                    );

            ", modifiedByParam, fieldTypeId, valueParam);

        }

        private string createUpdateFieldSql(string param, string dataObjectIdParam, string fieldType)
        {
            return string.Format(@"

                            UPDATE Fields SET `value` = @{0} WHERE DataObjectId = UNHEX(@{1}) AND FieldTypeId = UNHEX('{2}');

            ", param, dataObjectIdParam, fieldType);
        }

        private string createUpdateProfileFieldSql(string param, string fieldTypeId, string profileFieldType, string valueParam)
        {
            return string.Format(@"

                                        UPDATE Fields
                                        SET `value` = @{0}
                                        WHERE FieldTypeid = UNHEX('{1}')
                                        AND DataObjectid IN (
                                            SELECT t.DataObjectid
                                            FROM (
                                                SELECT DataObjectid
                                                FROM Fields
                                                WHERE FieldTypeid = UNHEX('{2}')
                                                AND `value` = @{3}
                                            ) AS t
                                        );

            ", param, fieldTypeId, profileFieldType, valueParam);

        }

        private void AddParam(IDbCommand cmd, string name, MySqlDbType dataType, object val)
        {
            var param = new MySqlParameter("@" + name, dataType);
            param.Value = val;
            cmd.Parameters.Add(param);
        }
    }
}
