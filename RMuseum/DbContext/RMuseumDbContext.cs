using Microsoft.EntityFrameworkCore;
using RMuseum.Models.Artifact;
using RMuseum.Models.Bookmark;
using RMuseum.Models.GanjoorAudio;
using RMuseum.Models.UploadSession;
using RMuseum.Models.GanjoorIntegration;
using RMuseum.Models.ImportJob;
using RMuseum.Models.Note;
using RSecurityBackend.DbContext;
using RSecurityBackend.Models.Auth.Db;
using System;
using RMuseum.Models.Ganjoor;
using RMuseum.Models.MusicCatalogue;
using RMuseum.Models.Accounting;
using Microsoft.Extensions.Configuration;
using System.IO;
using RMuseum.Models.FAQ;
using RMuseum.Models.PDFLibrary;
using RMuseum.Models.ExternalFTPUpload;
using RMuseum.Models.PDFUserTracking;

namespace RMuseum.DbContext
{
    /// <summary>
    /// Museum Database Context
    /// </summary>
    public class RMuseumDbContext : RSecurityDbContext<RAppUser, RAppRole, Guid>
    {
        public RMuseumDbContext(DbContextOptions<RMuseumDbContext> options) : base(options)
        {
            IConfigurationRoot configuration = new ConfigurationBuilder()
                   .SetBasePath(Directory.GetCurrentDirectory()).AddJsonFile("appsettings.json")
                   .Build();
            if (bool.Parse(configuration["DatabaseMigrate"]))
            {
                Database.SetCommandTimeout(18000);//set time out for migration to 5 hours
                Database.Migrate();
            }
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="builder"></param>
        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<RArtifactMasterRecord>()
                .HasIndex(m => m.FriendlyUrl)
                .IsUnique();

            builder.Entity<RArtifactItemRecord>()
                .HasIndex(i => new { i.RArtifactMasterRecordId, i.FriendlyUrl })
                .IsUnique();

            builder.Entity<RArtifactItemRecord>()
                .HasIndex(i => new { i.RArtifactMasterRecordId, i.Order })
                .IsUnique();

            builder.Entity<RTag>()
                .HasIndex(t => t.FriendlyUrl);

            builder.Entity<RTagValue>()
                .HasIndex(t => t.FriendlyUrl);

            builder.Entity<Recitation>()
                .HasIndex(p => p.GanjoorPostId);

            builder.Entity<GanjoorCat>()
                .HasIndex(c => c.FullUrl);

            builder.Entity<GanjoorPoem>()
                .HasIndex(c => c.FullUrl);

            builder.Entity<GanjoorPage>()
                 .HasIndex(c => c.FullUrl);

            builder.Entity<GanjoorSinger>()
                .HasIndex(c => c.Name);

            builder.Entity<GanjoorTrack>()
                .HasIndex(c => c.Name);

            builder.Entity<GanjoorComment>()
                .HasIndex(c => c.CommentDate);

            builder.Entity<ImportJob>()
               .Property(c => c.ProgressPercent)
               .HasColumnType("decimal(18,2)");

            builder.Entity<GanjoorComment>()
                .HasIndex(c => c.Status);

            builder.Entity<GanjoorPoem>()
                .HasIndex(c => c.Id);

            builder.Entity<Recitation>()
                .HasIndex(c => c.GanjoorAudioId);

            builder.Entity<Recitation>()
                .HasIndex(c => new { c.ReviewStatus, c.GanjoorPostId });

            builder.Entity<RArtifactMasterRecord>()
                .HasIndex(c => c.LastModified);

            builder.Entity<GanjoorPoet>()
               .HasIndex(c => new { c.Published, c.Id })
               .IncludeProperties(c => new { c.Name, c.Nickname, c.RImageId });

            builder.Entity<GanjoorCat>()
                .HasIndex(c => new { c.ParentId, c.PoetId })
                .IncludeProperties(c => c.Id);

            builder.Entity<PoemMusicTrack>()
                .HasIndex(c => new { c.Approved, c.Rejected });

            builder.Entity<PDFGanjoorLink>()
                .HasIndex(l => new { l.ReviewResult, l.Synchronized });

            builder.Entity<RArtifactMasterRecord>()
                .HasIndex(c => new { c.CoverItemIndex, c.Status });


            builder.Entity<GanjoorLanguage>()
                .HasIndex(m => m.Name)
                .IsUnique();

            builder.Entity<GanjoorUserBookmark>()
                .HasIndex(b => new { b.UserId, b.PoemId, b.CoupletIndex });

            builder.Entity<GanjoorVerseNumber>()
                .HasIndex(n => new { n.NumberingId, n.PoemId, n.CoupletIndex })
                .IsUnique();

            builder.Entity<GanjoorVerseNumber>()
                .HasIndex(n => new { n.PoemId, n.CoupletIndex });

            builder.Entity<GanjoorVerse>()
                .HasIndex(v => v.PoemId);//the next statement causes a drop index in the migration which this line prevents it

            builder.Entity<GanjoorVerse>()
                .HasIndex(v => new { v.PoemId, v.CoupletIndex });

            builder.Entity<GanjoorCachedRelatedPoem>()
                .HasIndex(c => new { c.PoemId });

            builder.Entity<GanjoorCachedRelatedPoem>()
                .HasIndex(c => new { c.FullUrl });

            builder.Entity<GanjoorDonation>()
              .Property(c => c.Amount)
              .HasColumnType("decimal(18,2)");

            builder.Entity<GanjoorDonation>()
             .Property(c => c.Remaining)
             .HasColumnType("decimal(18,2)");

            builder.Entity<GanjoorExpense>()
             .Property(c => c.Amount)
             .HasColumnType("decimal(18,2)");

            builder.Entity<DonationExpenditure>()
            .Property(c => c.Amount)
            .HasColumnType("decimal(18,2)");

            builder.Entity<GanjoorGeoLocation>()
              .Property(c => c.Latitude)
              .HasColumnType("decimal(12,9)");

            builder.Entity<GanjoorGeoLocation>()
              .Property(c => c.Longitude)
              .HasColumnType("decimal(12,9)");

            builder.Entity<RecitationUserUpVote>()
               .HasIndex(v => new { v.RecitationId, v.UserId })
               .IsUnique();

            builder.Entity<GanjoorUserPoemVisit>()
                .HasIndex(v => v.UserId);

            builder.Entity<GanjoorUserPoemVisit>()
                .HasIndex(v => new { v.UserId, v.PoemId });

            builder.Entity<GanjoorPoemSection>()
                .HasIndex(v => new { v.PoemId, v.Index });

            builder.Entity<GanjoorPoemSection>()
                .HasIndex(v => new { v.RhymeLetters });

            builder.Entity<GanjoorPoemSection>()
                .HasIndex(v => new { v.GanjoorMetreId, v.RhymeLetters });

            builder.Entity<GanjoorPoemSection>()
                .HasIndex(v => new { v.GanjoorMetreId, v.RhymeLetters, v.Id});

            builder.Entity<GanjoorPoemSection>()
                .HasIndex(v => new { v.GanjoorMetreId, v.RhymeLetters, v.SectionType });

            builder.Entity<GanjoorCachedRelatedSection>()
                .HasIndex(v => new { v.PoemId, v.SectionIndex });

            builder.Entity<PDFVisitRecord>()
                .HasIndex(v => new { v.RAppUserId, v.PDFBookId });

            // SQL Server rejects this without an explicit override: AspNetUsers can reach
            // PDFPageCommentReports two ways otherwise - directly via ReporterId (cascade,
            // EF Core's default for a required FK), and indirectly via
            // PDFPageComments.UserId -> PDFPageComments -> PDFPageCommentReports (also
            // cascade by default) - two cascade paths to the same table, which SQL Server
            // flags as a possible multiple-cascade-paths/cycle risk and refuses to create.
            // Breaking the PDFPageComment link specifically (rather than ReporterId) is the
            // right one to give up - this app only ever soft-deletes comments (see
            // PDFPageComment's own doc comment on Status), so a hard delete cascading from a
            // comment down to its reports was never something this app relied on anyway.
            builder.Entity<PDFPageCommentReport>()
                .HasOne(r => r.PDFPageComment)
                .WithMany()
                .HasForeignKey(r => r.PDFPageCommentId)
                .OnDelete(DeleteBehavior.NoAction);

            // Enforces "at most one PUBLISHED review per (book, user)" at the data layer -
            // deliberately a FILTERED unique index, not a plain one, because PDFBookReview
            // uses soft-delete (Status = Deleted keeps the row, see PDFBookReview's own doc
            // comment): a plain unique index on (PDFBookId, UserId) would still count a
            // deleted review's row as occupying that pair, so submitting a brand-new review
            // after deleting an old one for the same book would hit a duplicate-key error at
            // the database even though SubmitPDFBookReviewAsync's own "already reviewed" check
            // already correctly ignores deleted rows (Status == Published only) - this was an
            // actual, observed bug (SqlException on the unique index after delete-then-resubmit),
            // not a hypothetical one. The filter mirrors that same Published-only condition so
            // the database enforces exactly the rule the application layer already intends,
            // instead of a stricter one it never asked for. 4 is PublishStatus.Published's own
            // underlying int value (see that enum) - HasFilter takes a raw SQL predicate, not a
            // C# expression, so the enum name itself can't be referenced here directly.
            builder.Entity<PDFBookReview>()
                .HasIndex(r => new { r.PDFBookId, r.UserId })
                .IsUnique()
                .HasFilter("[Status] = 4");

            // enforces "exactly one vote per (review, user)" the same way
            builder.Entity<PDFBookReviewVote>()
                .HasIndex(v => new { v.PDFBookReviewId, v.UserId })
                .IsUnique();

            // Same multiple-cascade-paths problem as PDFPageCommentReport above, same fix,
            // same reasoning: AspNetUsers can reach PDFBookReviewVotes two ways otherwise -
            // directly via PDFBookReviewVote.UserId, and indirectly via
            // PDFBookReview.UserId -> PDFBookReviews -> PDFBookReviewVotes. Breaking the
            // PDFBookReview link (not the direct user link) is the one to give up, matching
            // the same choice made there.
            builder.Entity<PDFBookReviewVote>()
                .HasOne(v => v.PDFBookReview)
                .WithMany()
                .HasForeignKey(v => v.PDFBookReviewId)
                .OnDelete(DeleteBehavior.NoAction);

            // Same multiple-cascade-paths problem as PDFBookReviewVote above, same fix, same
            // reasoning: AspNetUsers can reach PDFBookReviewReports two ways otherwise -
            // directly via PDFBookReviewReport.ReporterId, and indirectly via
            // PDFBookReview.UserId -> PDFBookReviews -> PDFBookReviewReports.
            builder.Entity<PDFBookReviewReport>()
                .HasOne(r => r.PDFBookReview)
                .WithMany()
                .HasForeignKey(r => r.PDFBookReviewId)
                .OnDelete(DeleteBehavior.NoAction);
        }


        /// <summary>
        /// Picture Files
        /// </summary>
        public DbSet<RPictureFile> PictureFiles { get; set; }

        /// <summary>
        /// Item Attributes
        /// </summary>
        public DbSet<RTag> Tags { get; set; }

        /// <summary>
        /// Artifacts
        /// </summary>
        public DbSet<RArtifactMasterRecord> Artifacts { get; set; }

        /// <summary>
        /// Items
        /// </summary>
        public DbSet<RArtifactItemRecord> Items { get; set; }


        /// <summary>
        /// Import Jobs
        /// </summary>
        public DbSet<ImportJob> ImportJobs { get; set; }

        /// <summary>
        /// Tags
        /// </summary>
        public DbSet<RTagValue> TagValues { get; set; }

        /// <summary>
        /// User Bookmarks
        /// </summary>
        public DbSet<RUserBookmark> UserBookmarks { get; set; }

        /// <summary>
        /// User Notes
        /// </summary>
        public DbSet<RUserNote> UserNotes { get; set; }

        /// <summary>
        /// Ganjoor Links
        /// </summary>
        public DbSet<GanjoorLink> GanjoorLinks { get; set; }


        /// <summary>
        /// Pinterest Links
        /// </summary>
        public DbSet<PinterestLink> PinterestLinks { get; set; }

        /// <summary>
        /// Ganjoor Audio Files
        /// </summary>
        public DbSet<Recitation> Recitations { get; set; }

        /// <summary>
        /// Upload Sessions
        /// </summary>
        public DbSet<UploadSession> UploadSessions { get; set; }

        /// <summary>
        /// Uploaded files
        /// </summary>
        public DbSet<UploadSessionFile> UploadedFiles { get; set; }

        /// <summary>
        /// User Recitation Profiles
        /// </summary>
        public DbSet<UserRecitationProfile> UserRecitationProfiles { get; set; }

        /// <summary>
        /// Ganjoor Poets
        /// </summary>
        public DbSet<GanjoorPoet> GanjoorPoets { get; set; }

        /// <summary>
        /// Ganjoor Categories
        /// </summary>
        public DbSet<GanjoorCat> GanjoorCategories { get; set; }

        /// <summary>
        /// Ganjoor Poems
        /// </summary>
        public DbSet<GanjoorPoem> GanjoorPoems { get; set; }

        /// <summary>
        /// Ganjoor Verses
        /// </summary>
        public DbSet<GanjoorVerse> GanjoorVerses { get; set; }

        /// <summary>
        /// Narration Publishing Tracker
        /// </summary>
        public DbSet<RecitationPublishingTracker> RecitationPublishingTrackers { get; set; }

        /// <summary>
        /// Ganjoor Pages
        /// </summary>
        public DbSet<GanjoorPage> GanjoorPages { get; set; }

        /// <summary>
        /// Ganjoor Metres
        /// </summary>
        public DbSet<GanjoorMetre> GanjoorMetres { get; set; }


        /// <summary>
        /// singers
        /// </summary>
        public DbSet<GanjoorSinger> GanjoorSingers { get; set; }

        /// <summary>
        /// music tracks
        /// </summary>
        public DbSet<GanjoorTrack> GanjoorMusicCatalogueTracks { get; set; }

        /// <summary>
        /// golha tracks
        /// </summary>
        public DbSet<GolhaTrack> GolhaTracks { get; set; }

        /// <summary>
        /// GolhaCollection 
        /// </summary>
        public DbSet<GolhaCollection> GolhaCollections { get; set; }

        /// <summary>
        /// GolhaPrograms 
        /// </summary>
        public DbSet<GolhaProgram> GolhaPrograms { get; set; }

        /// <summary>
        /// PoemMusicTracks
        /// </summary>
        public DbSet<PoemMusicTrack> GanjoorPoemMusicTracks { get; set; }

        /// <summary>
        /// Ganjoor Comments
        /// </summary>
        public DbSet<GanjoorComment> GanjoorComments { get; set; }

        /// <summary>
        /// Ganjoor Reported Comments
        /// </summary>
        public DbSet<GanjoorCommentAbuseReport> GanjoorReportedComments { get; set; }

        /// <summary>
        /// Ganjoor Page Snapshots
        /// </summary>
        public DbSet<GanjoorPageSnapshot> GanjoorPageSnapshots { get; set; }


        /// <summary>
        /// Ganjoor Site Bannaers
        /// </summary>
        public DbSet<GanjoorSiteBanner> GanjoorSiteBanners { get; set; }

        /// <summary>
        /// Ganjoor Health Check Errors
        /// </summary>
        public DbSet<GanjoorHealthCheckError> GanjoorHealthCheckErrors { get; set; }

        /// <summary>
        /// donations
        /// </summary>
        public DbSet<GanjoorDonation> GanjoorDonations { get; set; }

        /// <summary>
        /// expenses
        /// </summary>
        public DbSet<GanjoorExpense> GanjoorExpenses { get; set; }

        /// <summary>
        /// donation expenditures
        /// </summary>
        public DbSet<DonationExpenditure> DonationExpenditure { get; set; }

        /// <summary>
        /// poem corrections
        /// </summary>
        public DbSet<GanjoorPoemCorrection> GanjoorPoemCorrections { get; set; }

        /// <summary>
        /// languages for translation
        /// </summary>
        public DbSet<GanjoorLanguage> GanjoorLanguages { get; set; }

        /// <summary>
        /// poem translations
        /// </summary>
        public DbSet<GanjoorPoemTranslation> GanjoorPoemTranslations { get; set; }

        /// <summary>
        /// ganjoor bookmarks
        /// </summary>
        public DbSet<GanjoorUserBookmark> GanjoorUserBookmarks { get; set; }

        /// <summary>
        /// ganjoor numbering schemas
        /// </summary>
        public DbSet<GanjoorNumbering> GanjoorNumberings { get; set; }

        /// <summary>
        /// ganjoor verse numbers
        /// </summary>
        public DbSet<GanjoorVerseNumber> GanjoorVerseNumbers { get; set; }

        /// <summary>
        /// ganjoor half centuries
        /// </summary>
        public DbSet<GanjoorCentury> GanjoorCenturies { get; set; }

        /// <summary>
        /// ganjoor cities
        /// </summary>
        public DbSet<GanjoorGeoLocation> GanjoorGeoLocations { get; set; }

        /// <summary>
        /// related poems to each poem (having same rhyme letters and prosody metre)
        /// </summary>
        public DbSet<GanjoorCachedRelatedPoem> GanjoorCachedRelatedPoems { get; set; }

        /// <summary>
        /// Reported User Notes
        /// </summary>
        public DbSet<RUserNoteAbuseReport> ReportedUserNotes { get; set; }

        /// <summary>
        /// recitation error reports
        /// </summary>
        public DbSet<RecitationErrorReport> RecitationErrorReports { get; set; }

        /// <summary>
        /// recitation user up votes
        /// </summary>
        public DbSet<RecitationUserUpVote> RecitationUserUpVotes { get; set; }

        /// <summary>
        /// recitation approved mistakes
        /// </summary>
        public DbSet<RecitationApprovedMistake> RecitationApprovedMistakes { get; set; }

        /// <summary>
        /// probable metres
        /// </summary>
        public DbSet<GanjoorPoemProbableMetre> GanjoorPoemProbableMetres { get; set; }

        /// <summary>
        /// ganjoor user history track items (stored by his or her choice)
        /// </summary>
        public DbSet<GanjoorUserPoemVisit> GanjoorUserPoemVisits { get; set; }

        /// <summary>
        /// suggested spec line for poets
        /// </summary>
        public DbSet<GanjoorPoetSuggestedSpecLine> GanjoorPoetSuggestedSpecLines { get; set; }

        /// <summary>
        /// suggested pictures for poets
        /// </summary>
        public DbSet<GanjoorPoetSuggestedPicture> GanjoorPoetSuggestedPictures { get; set; }

        /// <summary>
        /// faq categories
        /// </summary>
        public DbSet<FAQCategory> FAQCategories { get; set; }

        /// <summary>
        /// faq items
        /// </summary>
        public DbSet<FAQItem> FAQItems { get; set; }

        /// <summary>
        /// Temporary Model contianing duplicated poems information
        /// </summary>
        public DbSet<GanjoorDuplicate> GanjoorDuplicates { get; set; }

        /// <summary>
        /// poem sections
        /// </summary>
        public DbSet<GanjoorPoemSection> GanjoorPoemSections { get; set; }

        /// <summary>
        /// related sections to each section (having same rhyme letters and prosody metre)
        /// </summary>
        public DbSet<GanjoorCachedRelatedSection> GanjoorCachedRelatedSections { get; set; }

        /// <summary>
        /// section correctons
        /// </summary>
        public DbSet<GanjoorPoemSectionCorrection> GanjoorPoemSectionCorrections { get; set; }


        /// <summary>
        /// Updating related sections logs
        /// </summary>
        public DbSet<UpdatingRelSectsLog> UpdatingRelSectsLogs{ get; set; }

        /// <summary>
        /// PoemGeoDateTags
        /// </summary>
        public DbSet<PoemGeoDateTag> PoemGeoDateTags { get; set; }

        /// <summary>
        /// People tags
        /// </summary>
        public DbSet<GanjoorRelatedPerson> GanjoorRelatedPersons { get; set; }

        /// <summary>
        /// Books (PDF Library)
        /// </summary>
        public DbSet<Book> Books { get; set; }

        /// <summary>
        /// Authurs
        /// </summary>
        public DbSet<Author> Authors { get; set; }

        /// <summary>
        /// Multi Volume PDF Collections
        /// </summary>
        public DbSet<MultiVolumePDFCollection> MultiVolumePDFCollections { get; set; }

        /// <summary>
        /// PDF Books
        /// </summary>
        public DbSet<PDFBook> PDFBooks { get; set; }

        /// <summary>
        /// PDF Pages
        /// </summary>
        public DbSet<PDFPage> PDFPages { get; set; }

        /// <summary>
        /// PDF Sources
        /// </summary>
        public DbSet<PDFSource> PDFSources { get; set; }

        /// <summary>
        /// Queued FTP Uploads
        /// </summary>
        public DbSet<QueuedFTPUpload> QueuedFTPUploads { get; set; }

        /// <summary>
        /// PDF Ganjoor Links
        /// </summary>
        public DbSet<PDFGanjoorLink> PDFGanjoorLinks { get; set; }

        /// <summary>
        /// OCR Queue Items
        /// </summary>
        public DbSet<OCRQueue> OCRQueuedItems { get; set; }

        /// <summary>
        /// PDF Download Queue
        /// </summary>
        public DbSet<QueuedPDFBook> QueuedPDFBooks { get; set; }

        /// <summary>
        /// User Bookmarks
        /// </summary>
        public DbSet<PDFUserBookmark> PDFUserBookmarks { get; set; }

        /// <summary>
        /// Visit Records
        /// </summary>
        public DbSet<PDFVisitRecord> PDFVisitRecords { get; set; }

        /// <summary>
        /// user-created book shelves (synced with the client's local shelves)
        /// </summary>
        public DbSet<PDFShelf> PDFShelves { get; set; }

        /// <summary>
        /// book membership in shelves (synced with the client's local shelf-book links)
        /// </summary>
        public DbSet<PDFShelfBook> PDFShelfBooks { get; set; }

        /// <summary>
        /// user study log entries (synced with the client's local study log; also the source of
        /// each user's current per-book reading position - see PDFStudyLogEntry's doc comment)
        /// </summary>
        public DbSet<PDFStudyLogEntry> PDFStudyLogEntries { get; set; }

        /// <summary>
        /// pinned authors (synced with the client's local pinned authors)
        /// </summary>
        public DbSet<PDFPinnedAuthor> PDFPinnedAuthors { get; set; }

        /// <summary>
        /// user reports against books (copyright, incorrect metadata, other)
        /// </summary>
        public DbSet<PDFBookReport> PDFBookReports { get; set; }

        /// <summary>
        /// public comments on PDF pages, with threaded replies (Phase 1 - see
        /// PDFPageComment's own doc comment)
        /// </summary>
        public DbSet<PDFPageComment> PDFPageComments { get; set; }

        /// <summary>
        /// user reports against page comments (spam, offensive, harassment, other)
        /// </summary>
        public DbSet<PDFPageCommentReport> PDFPageCommentReports { get; set; }

        /// <summary>
        /// user reviews of books - text plus an optional rating, one per (book, user) - see
        /// PDFBookReview's own doc comment
        /// </summary>
        public DbSet<PDFBookReview> PDFBookReviews { get; set; }

        /// <summary>
        /// likes/dislikes on book reviews - see PDFBookReviewVote's own doc comment
        /// </summary>
        public DbSet<PDFBookReviewVote> PDFBookReviewVotes { get; set; }

        /// <summary>
        /// user reports against book reviews (spam, offensive, harassment, other)
        /// </summary>
        public DbSet<PDFBookReviewReport> PDFBookReviewReports { get; set; }


        /// <summary>
        /// ganjoor-poem match findings
        /// </summary>
        public DbSet<GanjoorPoemMatchFinding> GanjoorPoemMatchFindings { get; set; }

        /// <summary>
        /// AI Queue Items
        /// </summary>
        public DbSet<AIQueue> AIQueuedItems { get; set; }

        /// <summary>
        /// unrevised texts
        /// </summary>
        public DbSet<PDFPageUnrevisedText> PDFPageUnrevisedTexts { get; set; }

        /// <summary>
        /// PDFBook duplicate candidates awaiting/undergone human review
        /// </summary>
        public DbSet<PDFBookDuplicateCandidate> PDFBookDuplicateCandidates { get; set; }

        /// <summary>
        /// PDFBook duplicate detection progress (for resumable detection runs)
        /// </summary>
        public DbSet<PDFBookDuplicateDetectionState> PDFBookDuplicateDetectionStates { get; set; }

        /// <summary>
        /// storage folders (FTP + local disk) still waiting on physical cleanup after their
        /// PDFBook's database row was removed
        /// </summary>
        public DbSet<PendingPDFStorageCleanup> PendingPDFStorageCleanups { get; set; }

        /// <summary>
        /// redirects from merged-away PDFBook ids to their living survivor
        /// </summary>
        public DbSet<PDFBookRedirect> PDFBookRedirects { get; set; }

    }
}
