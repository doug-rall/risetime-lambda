using Microsoft.EntityFrameworkCore.Metadata.Internal;
using System;
using System.Text;

namespace sserr.Common
{
    public static class TableFields
    {
        public static string FormatStartString = "<%";
        public static string FormatEndString = "%>";

        public static TableFieldGuid DefaultSilo => new TableFieldGuid("DFCB1778E31DB547A952C189B4A3A071");

        public static class Audio
        {
            public static TableFieldGuid DataObjectType => new TableFieldGuid("65F1746D2D8A43428845E18511EB8065");

            public static TableFieldGuid RecordingRights => new TableFieldGuid("6AD25A44B54AC14EAD2920EDF2902E97");
            public static TableFieldGuid IsrcCode => new TableFieldGuid("2FBCE150FCFA3B46BDE6DFDA26A14D84");
            public static TableFieldGuid RecordedDate => new TableFieldGuid("3CD395D9ADCEBC4D914D8B63C25A0099");
            public static TableFieldGuid PagesOfMusic => new TableFieldGuid("42B76F0033DD234CB36AEC78D50CD4C4");
            public static TableFieldGuid Source => new TableFieldGuid("49ACBD268B2F8446B58E545DF94D17D9");
            public static TableFieldGuid Keywords => new TableFieldGuid("504E5E69EF6AF7408C27F05C92A5D574");
            public static TableFieldGuid Subtitle => new TableFieldGuid("6538847FB917EE4696305192525DE904");
            public static TableFieldGuid CopyrightRegNo => new TableFieldGuid("6C4B3E0829AE94478F5096DB36BFCB74");
            public static TableFieldGuid Contributors => new TableFieldGuid("7E98FFC2A391114F887092F977B3FCC1");
            public static TableFieldGuid RecordedTime => new TableFieldGuid("83DA3E3ABF5B9E498C89DB9C471C3EB0");
            public static TableFieldGuid OriginalSeries => new TableFieldGuid("8F3EB9E2C94EB64C9BB22A87E6396D64");
            public static TableFieldGuid Purpose => new TableFieldGuid("A6A71F082767E441BE80C923808B7479");
            public static TableFieldGuid Title => new TableFieldGuid("BD930DA2D5F1944F8345B5CAE2FB48F2");
            public static TableFieldGuid Id => new TableFieldGuid("C1F6632B919F124FA2DAEFED72F4F311");
            public static TableFieldGuid Notes => new TableFieldGuid("C45CDDCD288547499F25172CE8FFF3ED");
            public static TableFieldGuid LegalNotes => new TableFieldGuid("0CE13CA6F50928D94B8D3B528F987B27");
            public static TableFieldGuid Season => new TableFieldGuid("C6891DF83DD2FF4EAA6B52781290036D");
            public static TableFieldGuid CopyrightDate => new TableFieldGuid("CE295B3707983A44A6AE1DF8AEF5D501");
            public static TableFieldGuid Usage => new TableFieldGuid("D1F590B74958494B950DF1A119B6BC76");
            public static TableFieldGuid Splits => new TableFieldGuid("A89B687F4F6111EABF57129D27A4875A");
            public static TableFieldGuid Status => new TableFieldGuid("FE7CA934CF2B11E9BF57129D27A4875A");
            public static TableFieldGuid ArrangerLastPaid => new TableFieldGuid("6831653B6A3EFEE3E2694B12855088C0");
            public static TableFieldGuid SeasonProduced => new TableFieldGuid("C6891DF83DD2FF4EAA6B52781290036D");
            public static TableFieldGuid UseDefaultSplitsFormula => new TableFieldGuid("6C0B185C06E966800CEF756008A3B888");
        }


        public static class AudioContainer
        {
            public static TableFieldGuid DataObjectType => new TableFieldGuid("AB632309CDEF094CA30A619BA52AC72C");

            public static TableFieldGuid Sequence => new TableFieldGuid("A4992C00C5A25F4B8E26EF5D484E7E9D");
            public static TableFieldGuid ElapsedTime => new TableFieldGuid("A5032B1B09C7A44B94EDE342C691DCB0");
            public static TableFieldGuid Audio => new TableFieldGuid("DB8AA96D2EB6B74FBB01793A8CF1A8BB");
            public static TableFieldGuid Id => new TableFieldGuid("F7A3CEA32D971A4FA7ACA153AB86E202");
        }

        public static class AudioContributor
        {
            public static TableFieldGuid DataObjectType => new TableFieldGuid("185EB80A420F11EABF57129D27A4875A");

            public static TableFieldGuid Publishers => new TableFieldGuid("073DA165421111EABF57129D27A4875A");
            public static TableFieldGuid Contributor => new TableFieldGuid("1D9E51B4420E11EABF57129D27A4875A");
            public static TableFieldGuid Guild => new TableFieldGuid("45C5D5CF51D311EABF57129D27A4875A");
            public static TableFieldGuid Function => new TableFieldGuid("6AA7982A420E11EABF57129D27A4875A");
            public static TableFieldGuid Contracted => new TableFieldGuid("71AEC5524E9011EABF57129D27A4875A");
            public static TableFieldGuid CopyrightOwner => new TableFieldGuid("78930647444B11EABF57129D27A4875A");
            public static TableFieldGuid PerfRts => new TableFieldGuid("832D0F74420E11EABF57129D27A4875A");
            public static TableFieldGuid SortId => new TableFieldGuid("054B603B989611EB8886126CC98F7A19");
            public static TableFieldGuid PerformanceClass => new TableFieldGuid("926846FC6ACD11EAA41E121E89D0A793");
            public static TableFieldGuid IsWgaWriter => new TableFieldGuid("B194C062BA30FF84FD8C43765DDCD796");
            public static TableFieldGuid Contract => new TableFieldGuid("FCE5ABF62970AB049FAFA0FA8A2779F4");
        }

        public static class AudioSplit
        {
            public static TableFieldGuid DataObjectType => new TableFieldGuid("1DE1996F4E9911EABF57129D27A4875A");

            public static TableFieldGuid Id => new TableFieldGuid("E245F9C1706211EAA41E121E89D0A793");
            public static TableFieldGuid ParticipantId => new TableFieldGuid("62A6B1364EA311EABF57129D27A4875A");
            public static TableFieldGuid PerformanceClass => new TableFieldGuid("68B45C524EA311EABF57129D27A4875A");
            public static TableFieldGuid Publisher => new TableFieldGuid("BE773185535911EABF57129D27A4875A");
            public static TableFieldGuid Contributor => new TableFieldGuid("973E0F49536911EABF57129D27A4875A");
            public static TableFieldGuid Perf_rts => new TableFieldGuid("6EDE64184EA311EABF57129D27A4875A");
            public static TableFieldGuid Wrt_share => new TableFieldGuid("77ABBB2C4EA311EABF57129D27A4875A");
            public static TableFieldGuid PercentOwn => new TableFieldGuid("7E5C21FF4EA311EABF57129D27A4875A");
            public static TableFieldGuid Percent_us_perf => new TableFieldGuid("8786EA7A4EA311EABF57129D27A4875A");
            public static TableFieldGuid Percent_intl_perf => new TableFieldGuid("8E63D32A4EA311EABF57129D27A4875A");
            public static TableFieldGuid Percent_coll_mech => new TableFieldGuid("999604684EA311EABF57129D27A4875A");
            public static TableFieldGuid Percent_pay_mech => new TableFieldGuid("A0B5732B4EA311EABF57129D27A4875A");
            public static TableFieldGuid Percent_int_pty => new TableFieldGuid("A81722404EA311EABF57129D27A4875A");
            public static TableFieldGuid SortId => new TableFieldGuid("E4BE51CA964D11EB8886126CC98F7A19");
            public static TableFieldGuid IsWgaWriter => new TableFieldGuid("12790A39B2D07B317AA65D58D57E8646");
            public static TableFieldGuid IpiCae => new TableFieldGuid("3F5A856567BD11EAA41E121E89D0A793");
        }

        public static class Beneficiary
        {
            public static TableFieldGuid DataObjectType => new TableFieldGuid("F58D9113A83E11EBA705126CC98F7A19");

            public static TableFieldGuid Address => new TableFieldGuid("B3D336E6A84C11EBA705126CC98F7A19");
            public static TableFieldGuid Email => new TableFieldGuid("FC6E016DA84C11EBA705126CC98F7A19");
            public static TableFieldGuid EstateName => new TableFieldGuid("E8D88443B2B111EBA705126CC98F7A19");
            public static TableFieldGuid Executor => new TableFieldGuid("40A6553CA84E11EBA705126CC98F7A19");
            public static TableFieldGuid Id => new TableFieldGuid("7FB55DF7A84C11EBA705126CC98F7A19");
            public static TableFieldGuid Phone => new TableFieldGuid("E26CFEF3A84C11EBA705126CC98F7A19");
            public static TableFieldGuid Split => new TableFieldGuid("8E8C981EA84D11EBA705126CC98F7A19");
            public static TableFieldGuid TaxId => new TableFieldGuid("1992FDA2B2B111EBA705126CC98F7A19");
            public static TableFieldGuid Type => new TableFieldGuid("B9E234F0A84B11EBA705126CC98F7A19");
            public static TableFieldGuid Street1 => new TableFieldGuid("075ED810B8C211EBA705126CC98F7A19");
            public static TableFieldGuid Street2 => new TableFieldGuid("0BBB0976B8C211EBA705126CC98F7A19");
            public static TableFieldGuid Street3 => new TableFieldGuid("251B1927CAB511EBA705126CC98F7A19");
            public static TableFieldGuid City => new TableFieldGuid("0FB32BDDB8C211EBA705126CC98F7A19");
            public static TableFieldGuid State => new TableFieldGuid("1331EF76B8C211EBA705126CC98F7A19");
            public static TableFieldGuid Zip => new TableFieldGuid("16A260D4B8C211EBA705126CC98F7A19");
            public static TableFieldGuid Country => new TableFieldGuid("1A37650DB8C211EBA705126CC98F7A19");
        }

        public static class Contract
        {
            public static TableFieldGuid DataObjectType => new TableFieldGuid("57952E34BAE411E9BF57129D27A4875A");

            public static TableFieldGuid Function => new TableFieldGuid("9B5624EBBAE411E9BF57129D27A4875A");
            public static TableFieldGuid Guild => new TableFieldGuid("88AE528EBAE411E9BF57129D27A4875A");
            public static TableFieldGuid Id => new TableFieldGuid("7F3CD79DBAE411E9BF57129D27A4875A");
            public static TableFieldGuid NoOfSegments => new TableFieldGuid("A6B5A286BAE411E9BF57129D27A4875A");
            public static TableFieldGuid Platform => new TableFieldGuid("97D97293BAE411E9BF57129D27A4875A");
            public static TableFieldGuid Rate => new TableFieldGuid("A21B39DEBAE411E9BF57129D27A4875A");
            public static TableFieldGuid PayCode => new TableFieldGuid("B07AD004AA3ACBDAF35B50270AF39C46");
            public static TableFieldGuid Publisher => new TableFieldGuid("FBFBA8C9476011EABF57129D27A4875A");
            public static TableFieldGuid Season => new TableFieldGuid("941DCF6DBAE411E9BF57129D27A4875A");
            public static TableFieldGuid Series => new TableFieldGuid("8D1D77A2BAE411E9BF57129D27A4875A");
            public static TableFieldGuid Temp => new TableFieldGuid("F4113EF5DD5B11E9BF57129D27A4875A");
            public static TableFieldGuid Type => new TableFieldGuid("D5C91F83476211EABF57129D27A4875A");

            public static TableFieldGuid LastModified => new TableFieldGuid("D642BE1CBECE11E9BF57129D27A4875A");
            public static TableFieldGuid IsWgaWriter => new TableFieldGuid("D63090167BE8CC3A9B867ACE9999E014");
            public static TableFieldGuid NonResidual => new TableFieldGuid("824B93C3398E90811B349B99D75EBCCA");
        }

        public static class Distribution
        {
            public static TableFieldGuid DataObjectType => new TableFieldGuid("0DB1A08D3B25F8448A18796C84F6638C");

            public static TableFieldGuid DistributionID => new TableFieldGuid("C091C814315918438E9794840C59226A");
            public static TableFieldGuid InternalOrderID => new TableFieldGuid("14987ACDDD25684D90244B622148C14C");
            public static TableFieldGuid DistributionTitle => new TableFieldGuid("AC44302C7C8317418966BF74694E47D7");
            public static TableFieldGuid OrderDate => new TableFieldGuid("BD83EDF4BCF6B04180CD42C8B6F2A7E1");
            public static TableFieldGuid DistributionDate => new TableFieldGuid("8AC5CE4A6F3CDA46961D193FCEA1B0CB");
            public static TableFieldGuid DistributionType => new TableFieldGuid("44973584A650834EB1468072E7B22C2B");
            public static TableFieldGuid DistributionStatus => new TableFieldGuid("82C0BC5C2B545C4E842673D13A8D926E");
            public static TableFieldGuid Platform => new TableFieldGuid("3A2788FEBF4DBF42B9C76E9C1D637E1F");
            public static TableFieldGuid Distributor => new TableFieldGuid("1A5F6742FE4B2B4C81BF71E6DA94D9B2");
            public static TableFieldGuid Series => new TableFieldGuid("D6B98A6AEC250F4AB2168772F9E2678C");
            public static TableFieldGuid Season => new TableFieldGuid("DF575DBB6EEB4147911547F9DAF295AA");
            public static TableFieldGuid EpisodeNumber => new TableFieldGuid("D88E5E77459B72479B15296DAFAB7477");
            public static TableFieldGuid ExternalEpisode => new TableFieldGuid("F247BB3CD4BA104F93F87039E0FB2858");
            public static TableFieldGuid SAMID => new TableFieldGuid("943424B3FDAA0C43A0CACFEBE199325F");
            public static TableFieldGuid FirstAirOrPublishDate => new TableFieldGuid("66BAD7F928A0A6488164442009AC2677");
            public static TableFieldGuid DistributionEndDate => new TableFieldGuid("7AD01673D28BC94DB5F2125D032A0672");
            public static TableFieldGuid DistributionNotes => new TableFieldGuid("24242F15B7E8F44E82647F031A9D5B98");
            public static TableFieldGuid DistributionLegalNotes => new TableFieldGuid("A4890AC67D72EE75888C965FEFF39D05");
            public static TableFieldGuid VersionId => new TableFieldGuid("9D7E4186AD383848AAC3175F316D0FD3");
            public static TableFieldGuid Keywords => new TableFieldGuid("ADF099AFF2753F782066B9EE09517D92");
            public static TableFieldGuid Synopsis => new TableFieldGuid("869C906242D3984B09CA1A406647B25D");
            public static TableFieldGuid Summary => new TableFieldGuid("03338F5320230C98408F5EB4319025DA");
            public static TableFieldGuid CollectionNotes => new TableFieldGuid("5CCCE22CF13BBF1F27169732BDC83FA5");
        }

        public static class Distributor
        {
            public static TableFieldGuid DataObjectType => new TableFieldGuid("CEE54CC0003BE3439794F15266919314");

            public static TableFieldGuid DistributorID => new TableFieldGuid("50D3106DD24F324183B771652E06C4E4");
            public static TableFieldGuid DistributorName => new TableFieldGuid("25C8067EC5BAD540969E1649BA3EF2D1");
            public static TableFieldGuid DistributionPlatformID => new TableFieldGuid("432DA7822C33024B94AB90A910CAE1EA");
            public static TableFieldGuid ContentTemplateID => new TableFieldGuid("C6C66B85C4269B4CB848CC6847760788");
            public static TableFieldGuid TechRequirements => new TableFieldGuid("17C5C71D8B88E742A5042BA215AE002E");
        }

        public static class Episode
        {
            public static TableFieldGuid DataObjectType => new TableFieldGuid("58B0A30750EF1748859904A1BE5F0563");

            public static TableFieldGuid CollectionType => new TableFieldGuid("18210A9C57D31A4D9D07849337B9608B");
            public static TableFieldGuid Distribution => new TableFieldGuid("2B00827B1C93FD42AEEB654A34DB7F15");
            public static TableFieldGuid Id => new TableFieldGuid("94351C1B99E40445B6C6B6CC5EF3B334");
            public static TableFieldGuid Keywords => new TableFieldGuid("ABAB78CB65E65E4BADB5F7500D5B6E0A");
            public static TableFieldGuid Language => new TableFieldGuid("D254E088DFCBB1BBDEC518B1CF39AE07");
            public static TableFieldGuid Notes => new TableFieldGuid("86364285116ED14EAD8E0012D4DB3412");
            public static TableFieldGuid NumberOfSegments => new TableFieldGuid("61C0200F4E002B4AB274A75171371BFB");
            public static TableFieldGuid ProdStatus => new TableFieldGuid("832E7352FE10744A9ADBAE6C36E88D45");
            public static TableFieldGuid ProductionType => new TableFieldGuid("D4A918B40458734F962670A5894D913B");
            public static TableFieldGuid Rundown => new TableFieldGuid("8BD8E0B0BDE33A4EA2864280C3A4CD79");
            public static TableFieldGuid Season => new TableFieldGuid("742ADEB365019148B0011A5FBB708632");
            public static TableFieldGuid Series => new TableFieldGuid("055FAF03F762FD4BA0887CE22AA114FA");
            public static TableFieldGuid ShowNumber => new TableFieldGuid("25472CF3ED64B94EA7B16F6CB5098DEB");
            public static TableFieldGuid Summary => new TableFieldGuid("5B3835AA0D826B4F939F68323B48DBC8");
            public static TableFieldGuid Synopsis => new TableFieldGuid("1F19E4A24AC6084485F2545B518450B0");
            public static TableFieldGuid Theme => new TableFieldGuid("D30D5CAADBA5D7438445576DFAF84D28");
            public static TableFieldGuid Title => new TableFieldGuid("5897CD1A4B6E994185F5CC578F6AA700");
            public static TableFieldGuid TotalElapsedTime => new TableFieldGuid("4BCB2729150D5F47B6C7E44E2FCB8D45");
            public static TableFieldGuid Versions => new TableFieldGuid("C691F2EC93BFB5429891DEED0C27A560");
            public static TableFieldGuid Distributions => new TableFieldGuid("DFC2C96FD4B97F49B1864692618D462B");
            public static TableFieldGuid EpisodeCollectionId => new TableFieldGuid("139148BD1BA60040A365711F9E2A4CDA");
            public static TableFieldGuid IsCanonical => new TableFieldGuid("91EE1008193F11EBA41E121E89D0A793");
            public static TableFieldGuid VideoId => new TableFieldGuid("1E72DB29F4038F4CE3AD3A461BD132D6");
            public static TableFieldGuid EditedFlag => new TableFieldGuid("2FB4746D3040B6B832EDE98581F70184");
        }

        public static class Goal
        {
            public static TableFieldGuid DataObjectType => new TableFieldGuid("1F6D88567E3DF24FB9C8A031DB41D33A");

            // Kept for audit only. Nothing writes to these after the taxonomy migration.
            public static TableFieldGuid SecondaryGoals => new TableFieldGuid("580FF222CF1BFE4D9EF3413417A53589");
            public static TableFieldGuid Goals => new TableFieldGuid("885FD55A6B27DA408CFADC61505431BE");

            public static TableFieldGuid TaxonomyGoals => new TableFieldGuid("16546C387CAC4147AC837B297A0AA3DA");
            public static TableFieldGuid TaxonomyOptionSet => new TableFieldGuid("D4C6998BBB10BA45A6EED4515CDBA4A7");
        }

        public static class Participant
        {
            public static TableFieldGuid DataObjectType => new TableFieldGuid("BA9C566DEA0C6D4D8462BE84A41A12EF");

            public static TableFieldGuid Aka => new TableFieldGuid("9262CE0AAD0C11EBA705126CC98F7A19");
            public static TableFieldGuid AliasFName => new TableFieldGuid("8423FA36AD0C11EBA705126CC98F7A19");
            public static TableFieldGuid AliasLName => new TableFieldGuid("886F39D2AD0C11EBA705126CC98F7A19");
            public static TableFieldGuid Email => new TableFieldGuid("9BEDFA00AD0C11EBA705126CC98F7A19");
            public static TableFieldGuid HireDate => new TableFieldGuid("A0F1D40BAD0C11EBA705126CC98F7A19");
            public static TableFieldGuid HireType => new TableFieldGuid("EB7FC8CEAD0D11EBA705126CC98F7A19");
            public static TableFieldGuid Phone => new TableFieldGuid("97FB7FE7AD0C11EBA705126CC98F7A19");

            public static TableFieldGuid Id => new TableFieldGuid("01DC34FC2289A34EB6BEC7E68FEE1207");
            public static TableFieldGuid MiddleInitial => new TableFieldGuid("9BDA3ECC97EEC945891A447CCD842CA5");
            public static TableFieldGuid FullName => new TableFieldGuid("A4FE91158302894D9CA89F44E9A915CD");
            public static TableFieldGuid LastName => new TableFieldGuid("D31C95A538B19E4189C254F8230FAA49");
            public static TableFieldGuid FirstName => new TableFieldGuid("D66D6CE621A87A47B163EB10404565B9");
            public static TableFieldGuid Status => new TableFieldGuid("CBB51A1BBED711E9BF57129D27A4875A");
            public static TableFieldGuid IpiCae => new TableFieldGuid("0CD8E03B832911EAA41E121E89D0A793");
            public static TableFieldGuid IsStaff => new TableFieldGuid("94F51B06B29211EBA705126CC98F7A19");

            public static TableFieldGuid LoanoutAddress => new TableFieldGuid("37684661B27E11EBA705126CC98F7A19");
            public static TableFieldGuid LoanoutCompany => new TableFieldGuid("2E5A9556B27E11EBA705126CC98F7A19");
            public static TableFieldGuid LoanoutContact => new TableFieldGuid("334B5D8FB27E11EBA705126CC98F7A19");
            public static TableFieldGuid LoanoutEIN => new TableFieldGuid("0338EB86B29211EBA705126CC98F7A19");
            public static TableFieldGuid LoanoutEmail => new TableFieldGuid("3F7D1057B27E11EBA705126CC98F7A19");
            public static TableFieldGuid LoanoutPhone => new TableFieldGuid("3B4695ACB27E11EBA705126CC98F7A19");
            public static TableFieldGuid AgentAttached => new TableFieldGuid("F31971ADBF8496508DF51F3B80C8226F");
            public static TableFieldGuid BusinessRepAttached => new TableFieldGuid("AB7894628B291D052631C1DD2812BF24");
            public static TableFieldGuid LegalRepAttached => new TableFieldGuid("A02894B366A06A673ADCFC122DAE5BDE");
            public static TableFieldGuid IsMinor => new TableFieldGuid("C96625846A32CB98D58490308251B3EA");
            public static TableFieldGuid Street1 => new TableFieldGuid("3BA07376B8C211EBA705126CC98F7A19");
            public static TableFieldGuid Street2 => new TableFieldGuid("3F305B80B8C211EBA705126CC98F7A19");
            public static TableFieldGuid Street3 => new TableFieldGuid("5B31247BCAB511EBA705126CC98F7A19");
            public static TableFieldGuid City => new TableFieldGuid("42AA7FB2B8C211EBA705126CC98F7A19");
            public static TableFieldGuid State => new TableFieldGuid("460ECFE7B8C211EBA705126CC98F7A19");
            public static TableFieldGuid Zip => new TableFieldGuid("4A1C43DFB8C211EBA705126CC98F7A19");
            public static TableFieldGuid Country => new TableFieldGuid("4D94AED4B8C211EBA705126CC98F7A19");
            public static TableFieldGuid PayeeName => new TableFieldGuid("E9604233BD8211EBA705126CC98F7A19");
            public static TableFieldGuid PaymentMode => new TableFieldGuid("99946C48BD8711EBA705126CC98F7A19");
            public static TableFieldGuid Pension => new TableFieldGuid("21E3EA4ABD8711EBA705126CC98F7A19");
            public static TableFieldGuid Notes => new TableFieldGuid("69871601BD8E11EBA705126CC98F7A19");
            public static TableFieldGuid HasLoanoutAddress => new TableFieldGuid("8C00BD03D43E11EBA705126CC98F7A19");
            public static TableFieldGuid Locked => new TableFieldGuid("6902B229EBD311EB9C0A126CC98F7A19");
            public static TableFieldGuid LegalNotes => new TableFieldGuid("EE7DC3F08775AA50E71E8E22856ECBCC");
            public static TableFieldGuid FriendlyName => new TableFieldGuid("44E9678422B9073CE6C866C1D6F448A9");
        }

        public static class ParticipantContainer
        {
            public static TableFieldGuid DataObjectType => new TableFieldGuid("A8534EB010A8DD44819C60D7FFD49873");

            public static TableFieldGuid Character => new TableFieldGuid("E2D8B8DF108A1D47BF09DEB34966BC8C");
            public static TableFieldGuid Function => new TableFieldGuid("0A35223EEB95F444A7D003DE19644487");
            public static TableFieldGuid Participant => new TableFieldGuid("EED27E7A8758524FB031846290EC4981");
            public static TableFieldGuid ParticpantType => new TableFieldGuid("2951154AED95AF49B1F0FAF63430A31D");
            public static TableFieldGuid Paycode => new TableFieldGuid("7A09FAB3735BCC41BE157AAE1E560E9D");
            public static TableFieldGuid PerformanceClass => new TableFieldGuid("C05935678F97174A94CD2FBD272EBF2A");
            public static TableFieldGuid PerformanceDate => new TableFieldGuid("707F80D6BAA5504FA914BAFAA144DE8E");
            public static TableFieldGuid PerformanceROB => new TableFieldGuid("09E6DCA5C6CACB4BBBEA2C7B91A0B727");
            public static TableFieldGuid Guild => new TableFieldGuid("7DE6DA5DDC9211E9BF57129D27A4875A");
            public static TableFieldGuid HasContract => new TableFieldGuid("7129F299DC9511E9BF57129D27A4875A");
            public static TableFieldGuid Contract => new TableFieldGuid("D8A7E67034C736826722517DCA3D6144");
        }

        public static class Role
        {
            public static TableFieldGuid DataObjectType => new TableFieldGuid("DF5CA2283F851C418A02F34EFAE9C91B");

            public static TableFieldGuid KeyCharacters => new TableFieldGuid("656BA779B7112B40B791D6EC09D639DB");
            public static TableFieldGuid Roles => new TableFieldGuid("644CDD7BB7988E49AB6D2D8C5374C937");
        }

        public static class Representative
        {
            public static TableFieldGuid DataObjectType => new TableFieldGuid("3AA61CD4A83F11EBA705126CC98F7A19");

            public static TableFieldGuid Address => new TableFieldGuid("CCE0DA5EA85111EBA705126CC98F7A19");
            public static TableFieldGuid Communications => new TableFieldGuid("B1F85B06A84D11EBA705126CC98F7A19");
            public static TableFieldGuid CompanyName => new TableFieldGuid("B1F1A162A85111EBA705126CC98F7A19");
            public static TableFieldGuid Contact => new TableFieldGuid("0E4F851EA84C11EBA705126CC98F7A19");
            public static TableFieldGuid Email => new TableFieldGuid("F0894780A85111EBA705126CC98F7A19");
            public static TableFieldGuid Id => new TableFieldGuid("830E6E86A85111EBA705126CC98F7A19");
            public static TableFieldGuid Phone => new TableFieldGuid("ECEA8840A85111EBA705126CC98F7A19");
            public static TableFieldGuid Type => new TableFieldGuid("873D9B6CA85111EBA705126CC98F7A19");
            public static TableFieldGuid Street1 => new TableFieldGuid("23F31011B8C211EBA705126CC98F7A19");
            public static TableFieldGuid Street2 => new TableFieldGuid("277D7E4DB8C211EBA705126CC98F7A19");
            public static TableFieldGuid Street3 => new TableFieldGuid("C4530428CAB411EBA705126CC98F7A19");
            public static TableFieldGuid City => new TableFieldGuid("2B073AAAB8C211EBA705126CC98F7A19");
            public static TableFieldGuid State => new TableFieldGuid("2EBC9707B8C211EBA705126CC98F7A19");
            public static TableFieldGuid Zip => new TableFieldGuid("3283D630B8C211EBA705126CC98F7A19");
            public static TableFieldGuid Country => new TableFieldGuid("3612A8DDB8C211EBA705126CC98F7A19");
        }

        public static class Season
        {
            public static TableFieldGuid DataObjectType => new TableFieldGuid("4B0D4148CA7E11E9BF57129D27A4875A");

            public static TableFieldGuid SeasonId => new TableFieldGuid("B30D6948CA7E11E9BF57129D27A4875A");
            public static TableFieldGuid VideoCount => new TableFieldGuid("B780D54ACA7E11E9BF57129D27A4875A");
            public static TableFieldGuid AudioCount => new TableFieldGuid("BB203643CA7E11E9BF57129D27A4875A");
            public static TableFieldGuid ParticipantCount => new TableFieldGuid("BF1F6E0CCA7E11E9BF57129D27A4875A");
            public static TableFieldGuid CollectionCount => new TableFieldGuid("C3833160CA7E11E9BF57129D27A4875A");
            public static TableFieldGuid OriginalUsePlatform => new TableFieldGuid("41D61052F3D71541ADEFE304E1147191");
            public static TableFieldGuid OriginalDistributor => new TableFieldGuid("9F18683229A8C6439A9414C06A938D79");
            public static TableFieldGuid EpisodeCount => new TableFieldGuid("CD510120E2898D40B85B5F8587D578DA");
            public static TableFieldGuid EpisodeStartNumber => new TableFieldGuid("63916C8353E2FC46A28EF6B73A7368DB");
        }

        public static class Segment
        {
            public static TableFieldGuid DataObjectType => new TableFieldGuid("3919DCC6ED98D649A392AE80D35958CC");

            public static TableFieldGuid Status => new TableFieldGuid("245F4BFF7193B54EB02CD69ABED81425");
            public static TableFieldGuid Goals => new TableFieldGuid("2B3045E32F9C3C418D1E6283B2C147B1");
            public static TableFieldGuid Notes => new TableFieldGuid("30E6E8654D24254291C34C7D05C2DE30");
            public static TableFieldGuid LegalNotes => new TableFieldGuid("66637B2A68877271B7F50B52D8164F7F");
            public static TableFieldGuid Series => new TableFieldGuid("423A6858B190234687E552AFCC8A1B20");
            public static TableFieldGuid SeasonCount => new TableFieldGuid("4B4E734F5F28364A9A0EC1F90475826B");
            public static TableFieldGuid Audio => new TableFieldGuid("6EA109DA64D2184ABD8BBEA72D308EE6");
            public static TableFieldGuid SegmentType => new TableFieldGuid("77199E1B48A9E44BB9A9C0E2472B3BCA");
            public static TableFieldGuid Synopsis => new TableFieldGuid("78F901EF0D5A8945BA1D364C7E458A65");
            public static TableFieldGuid UsageCount => new TableFieldGuid("7A543C71814E0147AA79D23DB5C6C892");
            public static TableFieldGuid Season => new TableFieldGuid("7BE4EF8F1D71F54F93523B30C304053A");
            public static TableFieldGuid Writer => new TableFieldGuid("7F61360FC15A31458C2337A9763AB8BA");
            public static TableFieldGuid HasMusic => new TableFieldGuid("850A958135D3FA47BE476DCBA6E3646F");
            public static TableFieldGuid Keywords => new TableFieldGuid("8D913329B06DE44D9568AFF6B0CFBEF4");
            public static TableFieldGuid Language => new TableFieldGuid("C223CF9126DD26CBB867197CD7E035E0");
            public static TableFieldGuid Roles => new TableFieldGuid("A6F7E4BFAEB9534491DDEC615BA3CBB9");
            public static TableFieldGuid ProdDate => new TableFieldGuid("A7A36D2D0787E04E9521EC2934DC6782");
            public static TableFieldGuid HasSong => new TableFieldGuid("C99348C7D7AB414DB00C3ECCC74A15EF");
            public static TableFieldGuid ElapsedTime => new TableFieldGuid("D32969EA8E4F7B4B91D035DC10ED9808");
            public static TableFieldGuid HasHomeVideo => new TableFieldGuid("D772929EE10E3E4A9CB7E73A1D50FF3E");
            public static TableFieldGuid Id => new TableFieldGuid("D8EA6547657FF449AFAAE9890A425D84");
            public static TableFieldGuid Summary => new TableFieldGuid("E55A7E09C749C9489EE4760805216C43");
            public static TableFieldGuid Title => new TableFieldGuid("EA2D93B09398A64491D853449451D9C4");
            public static TableFieldGuid ItemNo => new TableFieldGuid("FE26CABE35D5B64E8895DD3B92ED136F");
            public static TableFieldGuid SamId => new TableFieldGuid("A29FED5FEB9B11E9BF57129D27A4875A");
            public static TableFieldGuid OriginalReferenceNo => new TableFieldGuid("F983202009ED2D000437E588F2B293C4");
            public static TableFieldGuid Country => new TableFieldGuid("6C8C53654FA130C22DD136C73E40ED16");
            public static TableFieldGuid Company => new TableFieldGuid("2C2DAD4A8CC5096152985530DC2F3FCF");
            public static TableFieldGuid Funders => new TableFieldGuid("20487AEBD9D05C64A41B1F1B8F3AEC1A");
            public static TableFieldGuid AlternateTitle => new TableFieldGuid("7114200EE26356C6D74562061427D39D");
        }

        public static class SegmentContainer
        {
            public static TableFieldGuid DataObjectType => new TableFieldGuid("D84E44D8DCBC484FA664BD513030E323");

            public static TableFieldGuid Sequence => new TableFieldGuid("BCDF57700CCC5941969D7F7F023E3277");
            public static TableFieldGuid ElapsedTime => new TableFieldGuid("BED83305EE31CB4C937CA2EC668FD4C5");
            public static TableFieldGuid Id => new TableFieldGuid("CE82DAFE3D83154490B7A3E558C39663");
            public static TableFieldGuid Video => new TableFieldGuid("FCF38A5D8F24DE45999F4B696ED146A6");
        }

        public static class Series
        {
            public static TableFieldGuid DataObjectType => new TableFieldGuid("9FE61BC5CA7811E9BF57129D27A4875A");

            public static TableFieldGuid CurrentSeason => new TableFieldGuid("171EBE46CA7E11E9BF57129D27A4875A");
            public static TableFieldGuid OriginalUse => new TableFieldGuid("224867CCCA7C11E9BF57129D27A4875A");
            public static TableFieldGuid Name => new TableFieldGuid("3E2C0B70CA7A11E9BF57129D27A4875A");
            public static TableFieldGuid FirstSeason => new TableFieldGuid("6D7B0F50CA7B11E9BF57129D27A4875A");
            public static TableFieldGuid FirstProductionYear => new TableFieldGuid("7B305DF4CA7B11E9BF57129D27A4875A");
            public static TableFieldGuid Id => new TableFieldGuid("862E2ABDCA7911E9BF57129D27A4875A");
            public static TableFieldGuid Language => new TableFieldGuid("DAC83EF2CAA5B783D7D6F113F457451E");
            public static TableFieldGuid Seasons => new TableFieldGuid("AD444BAACA7E11E9BF57129D27A4875A");
            public static TableFieldGuid PerformanceClasses => new TableFieldGuid("B9857D86CA7F11E9BF57129D27A4875A");
            public static TableFieldGuid SegmentTypes => new TableFieldGuid("C3613503CA7D11E9BF57129D27A4875A");
        }

        public static class Talent
        {
            public static TableFieldGuid DataObjectType => new TableFieldGuid("DA63CDD5BAC311E9BF57129D27A4875A");

            public static TableFieldGuid Aka => new TableFieldGuid("0589B663A83711EBA705126CC98F7A19");
            public static TableFieldGuid AliasFName => new TableFieldGuid("FC694EC4A83611EBA705126CC98F7A19");
            public static TableFieldGuid AliasLName => new TableFieldGuid("0106DA17A83711EBA705126CC98F7A19");
            public static TableFieldGuid Email => new TableFieldGuid("F1174D7DA84311EBA705126CC98F7A19");

            public static TableFieldGuid HireDate => new TableFieldGuid("DE477C40A83B11EBA705126CC98F7A19");
            public static TableFieldGuid HireType => new TableFieldGuid("E3DBAB3EA83611EBA705126CC98F7A19");

            public static TableFieldGuid Phone => new TableFieldGuid("0FB4B41AA84411EBA705126CC98F7A19");
            public static TableFieldGuid IpiCae => new TableFieldGuid("EC25DFCD832811EAA41E121E89D0A793");
            public static TableFieldGuid MiddleInitial => new TableFieldGuid("E812F04EA83611EBA705126CC98F7A19");

            public static TableFieldGuid Activity => new TableFieldGuid("543C56E5BAC711E9BF57129D27A4875A");
            public static TableFieldGuid Contracts => new TableFieldGuid("4FD455F5BAC711E9BF57129D27A4875A");
            public static TableFieldGuid Fname => new TableFieldGuid("8F48E840BAC611E9BF57129D27A4875A");
            public static TableFieldGuid Guild => new TableFieldGuid("81AB5200BAC511E9BF57129D27A4875A");
            public static TableFieldGuid Function => new TableFieldGuid("AC5B288EBED711E9BF57129D27A4875A");
            public static TableFieldGuid Lname => new TableFieldGuid("77F338A2BAC611E9BF57129D27A4875A");
            public static TableFieldGuid Name => new TableFieldGuid("9944AECDBAC611E9BF57129D27A4875A");
            public static TableFieldGuid ParticipantId => new TableFieldGuid("8E3441DBBAC511E9BF57129D27A4875A");
            public static TableFieldGuid Profile => new TableFieldGuid("5838CEF4BAC711E9BF57129D27A4875A");
            public static TableFieldGuid Publisher => new TableFieldGuid("371331724F4F11EABF57129D27A4875A");
            public static TableFieldGuid Season => new TableFieldGuid("9A580C71BAC511E9BF57129D27A4875A");
            public static TableFieldGuid Series => new TableFieldGuid("9464E55EBAC511E9BF57129D27A4875A");
            public static TableFieldGuid Status => new TableFieldGuid("38260468BECF11E9BF57129D27A4875A");

            public static TableFieldGuid Representatives => new TableFieldGuid("250C30FFA83F11EBA705126CC98F7A19");
            public static TableFieldGuid Beneficiaries => new TableFieldGuid("5CE9AF7EA83E11EBA705126CC98F7A19");
            public static TableFieldGuid FriendlyName => new TableFieldGuid("DDBD31A5B52D999019F89A3241E0F986");
        }

        public static class Version
        {
            public static TableFieldGuid DataObjectType => new TableFieldGuid("7533E3690440C243A50F957B13280E5D");

            public static TableFieldGuid VersionId => new TableFieldGuid("6791DDBBAFED11EAA41E121E89D0A793");
            public static TableFieldGuid VersionType => new TableFieldGuid("875B583FB66E56458BD72BFE99E104A2");
            public static TableFieldGuid CollectionID => new TableFieldGuid("B8F057734EC8FE4A863BA984FE1F1D57");
            public static TableFieldGuid OriginalAudioID => new TableFieldGuid("59F19B82ADD482479B4AD09516ED36F6");
            public static TableFieldGuid OriginalVideoID => new TableFieldGuid("5C8C283B70E7F84784FA175172D5F9FF");
            public static TableFieldGuid DistributionID => new TableFieldGuid("262AB8EC5D664F448C2A66ADB1156126");
            public static TableFieldGuid SAMID => new TableFieldGuid("7A07F5B8C0BBD046BA4E34421AE8B876");
            public static TableFieldGuid Language => new TableFieldGuid("026FC1493B72E6D0C5E3B05C7893C096");
            public static TableFieldGuid VersionStatus => new TableFieldGuid("44CFE435BD0C6C4291E8DBF548990271");
            public static TableFieldGuid TechNotes => new TableFieldGuid("95F6B131614CDA4B96E5F9A288780AF3");
            public static TableFieldGuid Rundown => new TableFieldGuid("13789E25C11B6D4C9881F0D2F8097B23");
            public static TableFieldGuid Distributor => new TableFieldGuid("C8654165B9B511EAA41E121E89D0A793");
            public static TableFieldGuid Platform => new TableFieldGuid("8BEFB308B9B611EAA41E121E89D0A793");
            public static TableFieldGuid IsCanonical => new TableFieldGuid("048FB605193F11EBA41E121E89D0A793");
        }

        public static string Format(string formatString, params object[] args)
        {
            var subStr = formatString;
            var formatReplacementBuilder = new StringBuilder();

            var idx = subStr.IndexOf(FormatStartString, StringComparison.InvariantCulture);

            while (idx != -1)
            {
                formatReplacementBuilder.Append(subStr.Substring(0, idx));

                subStr = subStr.Substring(idx + FormatStartString.Length);

                var endIdx = subStr.IndexOf(FormatEndString, StringComparison.InvariantCulture);

                if (endIdx == -1)
                {
                    throw new ArgumentException("Unable to find end format string");
                }

                var valueStr = subStr.Substring(0, endIdx);

                var spls = valueStr.Split(new char[] { '.' }, StringSplitOptions.RemoveEmptyEntries);

                if (spls.Length != 3)
                {
                    throw new ArgumentException("Incorrect replacement length");
                }

                var obj = typeof(TableFields).GetNestedType(spls[0]).GetProperty(spls[1]).GetValue(null) as TableFieldGuid;
                var replacementValue = typeof(TableFieldGuid).GetProperty(spls[2]).GetValue(obj).ToString();

                formatReplacementBuilder.Append(replacementValue);

                subStr = subStr.Substring(endIdx + FormatEndString.Length);
                idx = subStr.IndexOf(FormatStartString, StringComparison.InvariantCulture);
            }

            formatReplacementBuilder.Append(subStr);

            return formatReplacementBuilder.ToString();
        }
    }

    public class TableFieldGuid
    {
        public string MySql { get; }
        public string Unhex { get; }
        public Guid Guid { get; }

        public TableFieldGuid(string mySqlGuid)
        {
            MySql = mySqlGuid;
            Unhex = string.Format("UNHEX('{0}')", mySqlGuid);
            Guid = sserr.Common.DataContext.getDotNetGuidFromMySqlGuid(mySqlGuid);
        }
    }
}
