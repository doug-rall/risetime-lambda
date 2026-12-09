using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Linq;

namespace sserr.Common
{
    public partial class DataContext
    {
        private void setIdentityField(DbConnection conn, DbTransaction transaction, Field field, IEnumerable<Field> fields, out Field compositeIdentifier, out Field segmentSamId)
        {
            segmentSamId = null;
            compositeIdentifier = null;

            if (field.FieldType.controlType == FieldControlType.identity && string.IsNullOrWhiteSpace(field.value))
            {
                var identity = getNextIdentityForFieldType(conn, transaction, field.FieldType.id).ToString();

                if (field.FieldType.id == TableFields.Series.Id.Guid || field.FieldType.id == TableFields.Distributor.DistributorID.Guid)
                {
                    identity = identity.PadLeft(3, '0'); // pad series identity or distributor identity
                }

                field.value = identity;
            }
            else if (field.FieldType.controlType == FieldControlType.segmentidentity && string.IsNullOrWhiteSpace(field.value))
            {
                var series = fields.FirstOrDefault(e => e.FieldType.key == "series");
                var season = fields.FirstOrDefault(e => e.FieldType.key == "season");
                var itemNo = "-1";

                int seriesId = -1;
                Guid seriesDataObjectId;

                if (Guid.TryParse(series.value, out seriesDataObjectId))
                {
                    itemNo = getNextIdentityForSegment(conn, transaction, seriesDataObjectId, Convert.ToInt32(season.value), out seriesId).ToString();
                }

                var paddedItemNo = itemNo.PadLeft(4, '0');
                var paddedSeries = seriesId.ToString().PadLeft(3, '0');
                field.value = paddedItemNo;

                segmentSamId = fields.FirstOrDefault(e => e.FieldType.key == "samId");

                if (segmentSamId != null)
                {
                    segmentSamId.value = paddedSeries + season.value.PadLeft(4, '0') + paddedItemNo;
                }

                compositeIdentifier = fields.FirstOrDefault(e => e.FieldType.controlType == FieldControlType.compositeidentity);

                if (compositeIdentifier != null)
                {
                    compositeIdentifier.value = $"{ season.value.PadLeft(2, '0') }-{ paddedItemNo }";
                }
            }
            else if (field.FieldType.controlType == FieldControlType.seriesidentity && string.IsNullOrWhiteSpace(field.value))
            {
                var series = fields.FirstOrDefault(e => e.FieldType.key == "name");

                if (series != null)
                {
                    field.value = getNextIdentityForSeries(series.value).ToString();
                }
            }
        }
    }
}
