using System.Collections.Generic;

namespace sserr.Common
{
    public partial class DataContext
    {
        public IEnumerable<DataObject> GetParticipantDataObjectsFromRole(string role, int depth = 0)
        {
            var predicate = string.Format(@"
                id IN (
                    SELECT UNHEX(
                            UPPER(
                                CONCAT(
                                    SUBSTRING(`value`, 7, 2),
                                    SUBSTRING(`value`, 5, 2),
                                    SUBSTRING(`value`, 3, 2),
                                    SUBSTRING(`value`, 1, 2),
                                    SUBSTRING(`value`, 12, 2),
                                    SUBSTRING(`value`, 10, 2),
                                    SUBSTRING(`value`, 17, 2),
                                    SUBSTRING(`value`, 15, 2),
                                    SUBSTRING(`value`, 20, 4),
                                    SUBSTRING(`value`, 25, 12)
                                ) 
                            )
                           )
                    FROM Fields 
                    WHERE FieldTypeId = (SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'participant_container' AND FieldTypeName = 'participant') 
                        AND DataObjectId IN (
                            SELECT DataObjectId 
                            FROM Fields
                            WHERE `value` = '{0}' 
                                AND FieldTypeId = (SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'participant_container' AND FieldTypeName = 'character')
                            GROUP BY DataObjectId
                    )
                    GROUP BY `value`
                )
            ", role);

            return _loadDataObjects(predicate, false, false, out int count, depth);
        }
    }
}
