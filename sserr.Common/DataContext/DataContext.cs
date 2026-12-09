using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using MySql.Data.MySqlClient;
using System.Data.Common;

namespace sserr.Common
{
    public partial class DataContext : DbContext
    {
        private const int _maxSearchResults = 2500;

        public static readonly ILoggerFactory DbCommandConsoleLoggerFactory = LoggerFactory.Create(builder => builder.AddConsole());

        private string _connectionString = null;

        public DbSet<DataObject> DataObjects { get; set; }
        public DbSet<ObjectType> DataObjectTypes { get; set; }
        public DbSet<Field> Fields { get; set; }
        public DbSet<FieldType> FieldTypes { get; set; }
        public DbSet<Collection> Collections { get; set; }

        public DbSet<KeyValuePair> Options { get; set; }

        public DbSet<KeyValuePair> WebLogEntries { get; set; }

        public DbSet<Rule> Rules { get; set; }
        public DbSet<RuleSet> RuleSets { get; set; }

        public DbSet<Role> Roles { get; set; }

        public DbSet<PaycodeRelation> PaycodeRelations { get; set; }
        public DbSet<FunctionDescription> FunctionDescriptions { get; set; }

        public DbSet<ControlledVocabulary> ControlledVocabularies { get; set; }
        public DbSet<ControlledVocabularyItem> ControlledVocabularyItems { get; set; }
        public DbSet<TaxonomyVocabularyItem> TaxonomyVocabularyItems { get; set; }
        public DbSet<AdminCharacterItem> AdminCharacterItems { get; set; }

        public DbSet<ParticipantGuild> ParticipantGuilds { get; set; }
        public DbSet<LastLogin> LastLogins { get; set; }
        //`public DbSet<SqlResults> Results { get; set; }

        public DbSet<EpisodeIdentity> EpisodeIdentities { get; set; }
        public DbSet<SegmentIdentity> SegmentIdentities { get; set; }

        public DbSet<SearchFieldType> SearchFieldTypes { get; set; }

        public DbSet<LogEntry> LogEntries { get; set; }

        public DataContext()
        {
            _connectionString = Config.DeployConfig.MySqlConnectionString;
        }

        public DataContext(string connectionString)
        {
            Database.SetCommandTimeout(300);
            _connectionString = connectionString;
        }

        // Each raw-SQL method owns its connection. Database.GetDbConnection() hands out the context's shared
        // connection, which MySql.Data 26 refuses to reuse once a caller's using-block has disposed it.
        private DbConnection CreateConnection()
        {
            return new MySqlConnection(_connectionString);
        }

        #region Setup Methods
        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            optionsBuilder.UseLoggerFactory(DbCommandConsoleLoggerFactory);
            optionsBuilder.UseMySQL(_connectionString).EnableSensitiveDataLogging(true);
        }

        public void EnsureDbSetup()
        {
            if (Config.DeployConfig.CanCreateDatabase)
            {
                var notCreated = Database.EnsureCreated();

                if (notCreated)
                {
                    var set = ContextSetupSet.GetContextSetupSet(this, Config.DeployConfig.S3AccessKey, Config.DeployConfig.S3SecretKey, Config.DeployConfig.S3BucketName, Config.DeployConfig.ContextSetupFilename);
                    PopulateInitialDBData(set);
                }
            }
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<DataObject>(entity =>
            {
                entity.HasKey(e => e.id);
                entity.Property(e => e.status).IsRequired();
                entity.Property(e => e.templateId);
                entity.Property(e => e.Created);
                entity.Property(e => e.CreatedBy);
                entity.Property(e => e.Modified);
                entity.Property(e => e.ModifiedBy);
            });

            modelBuilder.Entity<ObjectType>(entity =>
            {
                entity.HasKey(e => e.id);
            });

            modelBuilder.Entity<Field>(entity =>
            {
                entity.HasKey(e => e.id);
                entity.HasOne(d => d.DataObject)
                      .WithMany(p => p.fields);

                entity.HasOne(e => e.FieldType);
            });

            modelBuilder.Entity<FieldType>(entity =>
            {
                entity.HasKey(e => e.id);
                entity.Property(e => e.key).IsRequired();
                entity.Property(e => e.label);

                entity.Property(e => e.required).IsRequired();
                entity.Property(e => e.order).IsRequired();
                entity.Property(e => e.controlType).IsRequired();
                entity.Property(e => e.type).IsRequired();
                entity.Property(e => e.fullTextSearchable).IsRequired();
                entity.Property(e => e.optionSet);
                entity.Property(e => e.identity);

                //entity.HasMany(p => p.options);
                entity.Property(e => e.pattern);
                entity.Property(e => e.templateGuid);
                entity.Property(e => e.inlineStyle);
                entity.Property(e => e.queryText);
            });

            modelBuilder.Entity<Collection>(entity =>
            {
                entity.HasKey(e => new { e.id, e.silo });
                entity.Property(e => e.status).IsRequired();
                entity.HasMany(e => e.dataObjects);
            });

            modelBuilder.Entity<KeyValuePair>(entity =>
            {
                entity.HasKey(e => new { e.setId, e.key, e.value });
                entity.Property(e => e.order);
                entity.Property(e => e.isActive);
                // Computed by vw_KeyValuePairPath, not a real column; populated only by the
                // raw-SQL queries that join the view (GetDataObject, GetAdvancedSearchTerms, etc).
                entity.Ignore(e => e.pathLabel);
            });

            modelBuilder.Entity<Rule>(entity =>
            {
                entity.HasKey(e => e.id);
                entity.Property(e => e.memberName);
                entity.Property(e => e.operation);
                entity.Property(e => e.targetValue);
            });

            modelBuilder.Entity<RuleSet>(entity =>
            {
                entity.HasKey(e => e.id);
                entity.HasMany(e => e.rules);
            });

            modelBuilder.Entity<LogEntry>(entity =>
            {
                entity.HasKey(e => e.id);
                entity.Property(e => e.exceptionmessage);
                entity.Property(e => e.stacktrace);
                entity.Property(e => e.userAgent);
                entity.Property(e => e.source);
                entity.Property(e => e.created);
            });

            modelBuilder.Entity<Role>(entity =>
           {
               entity.HasKey(e => e.id);
               entity.Property(e => e.name);
               entity.Property(e => e.isKeyCharacter);
           });

            /* modelBuilder.Entity<SqlResults>(entity =>
             {
                 entity.HasKey(e => e.id);
                 entity.Property(e => e.header);
                 entity.HasMany(e => e.rows);
             });

             modelBuilder.Entity<SqlRow>(entity =>
             {
                 entity.HasKey(e => e.id);
                 entity.HasMany(e => e.columns);
             });*/

            modelBuilder.Entity<ParticipantGuild>(entity =>
            {
                entity.HasKey(e => e.id);
                entity.Property(e => e.PARTICIPANT_ID);
                entity.Property(e => e.FUNCTIONS);
                entity.Property(e => e.GUILD);
                entity.Property(e => e.MULTIPLE_GUILDS);
            });

            modelBuilder.Entity<LastLogin>(entity =>
           {
               entity.HasKey(e => e.email);
               entity.Property(e => e.date);
           });

            modelBuilder.Entity<SegmentIdentity>(entity =>
            {
                entity.HasKey(e => new { e.series, e.season });
                entity.Property(e => e.identity);
            });

            modelBuilder.Entity<EpisodeIdentity>(entity =>
            {
                entity.HasKey(e => new { e.series, e.season, e.production_type_id });
                entity.Property(e => e.identity);
            });

            modelBuilder.Entity<SearchFieldType>(entity =>
            {
                entity.HasKey(e => new { e.id, e.DataObjectTypeId });
                entity.Property(e => e.label);
                entity.Property(e => e.controlType);
            });
        }

        public void PopulateInitialDBData(ContextSetupSet contextSet)
        {
            foreach (var objectType in contextSet.ObjectTypes)
            {
                this.DataObjectTypes.Add(objectType);
            }

            foreach (var ruleSet in contextSet.RuleSets)
            {
                this.RuleSets.Add(ruleSet);
            }

            this.SaveChanges();
        }
        #endregion
    }
}
