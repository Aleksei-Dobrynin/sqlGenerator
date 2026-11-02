using SQLFileGenerator;
using Xunit;

namespace SqlGenerator.Tests;

/// <summary>
/// Q-43: FK из `ALTER TABLE ... ADD CONSTRAINT ... FOREIGN KEY ... REFERENCES ...`.
/// Регрессия на эталонном DDL (core_clean_arch_template): один ALTER с несколькими
/// `ADD CONSTRAINT` через запятую (`task.meeting`, `sys.custom_svg_icon`) терял все FK —
/// регэксп был рассчитан ровно на одну клаузу, оканчивающуюся `;`.
/// </summary>
public class ParserAlterTableFkTests
{
    private const string FileTable = """
        CREATE TABLE fs.file (
            id BIGSERIAL PRIMARY KEY,
            name TEXT NOT NULL
        );
        """;

    private const string EmployeeTable = """
        CREATE TABLE org.employee (
            id BIGSERIAL PRIMARY KEY,
            full_name TEXT NOT NULL
        );
        """;

    private static TableSchema Parse(string sql, string tableName)
        => SqlParser.ParsePostgresCreateTableScript(sql).Single(t => t.TableName == tableName);

    private static void AssertFk(TableSchema table, string column, string refTable, string refColumn, string? constraint)
    {
        var fk = Assert.Single(table.ForeignKeys, f => f.ColumnName == column);
        Assert.Equal(refTable, fk.ReferencesTable);
        Assert.Equal(refColumn, fk.ReferencesColumn);
        Assert.Equal(constraint, fk.ConstraintName);
        Assert.True(table.Columns.Single(c => c.Name == column).IsForeignKey, $"{column}.IsForeignKey");
    }

    // ---------- существующее поведение (зелёное до правки) ----------

    [Fact]
    public void SingleAlter_MultiLine_SchemaQualified()
    {
        var sql = EmployeeTable + """

            CREATE TABLE org.department (
                id BIGSERIAL PRIMARY KEY,
                head_employee_id BIGINT NULL
            );
            ALTER TABLE org.department
                ADD CONSTRAINT fk_department_head_employee
                FOREIGN KEY (head_employee_id) REFERENCES org.employee(id);
            """;

        var dept = Parse(sql, "org.department");

        AssertFk(dept, "head_employee_id", "org.employee", "id", "fk_department_head_employee");
        Assert.Single(dept.ForeignKeys);
    }

    [Fact]
    public void SingleAlter_QuotedIdentifiers_AreStripped()
    {
        var sql = """
            CREATE TABLE public."User" (
                "Id" SERIAL PRIMARY KEY
            );
            CREATE TABLE public."Order" (
                "Id" SERIAL PRIMARY KEY,
                "UserId" INT NOT NULL
            );
            ALTER TABLE public."Order" ADD CONSTRAINT "fk_Order_User" FOREIGN KEY ("UserId") REFERENCES public."User"("Id");
            """;

        var order = Parse(sql, "public.Order");

        AssertFk(order, "UserId", "public.User", "Id", "fk_Order_User");
    }

    [Fact]
    public void SingleAlter_LowerCaseKeywords_AndColumnCaseInsensitive()
    {
        var sql = """
            create table users (id serial primary key);
            create table posts (id serial primary key, author_id int not null);
            alter table posts add constraint fk_posts_author foreign key (AUTHOR_ID) references users(id);
            """;

        var posts = Parse(sql, "posts");

        var fk = Assert.Single(posts.ForeignKeys);
        Assert.Equal("users", fk.ReferencesTable);
        Assert.True(posts.Columns.Single(c => c.Name == "author_id").IsForeignKey);
    }

    [Fact]
    public void SingleAlter_ReferencesWithoutColumn_DefaultsToId()
    {
        var sql = """
            CREATE TABLE users (id SERIAL PRIMARY KEY);
            CREATE TABLE posts (id SERIAL PRIMARY KEY, author_id INT);
            ALTER TABLE posts ADD CONSTRAINT fk_posts_author FOREIGN KEY (author_id) REFERENCES users;
            """;

        AssertFk(Parse(sql, "posts"), "author_id", "users", "id", "fk_posts_author");
    }

    [Fact]
    public void Alter_DoesNotDuplicateInlineReferences()
    {
        var sql = """
            CREATE TABLE users (id SERIAL PRIMARY KEY);
            CREATE TABLE posts (id SERIAL PRIMARY KEY, author_id INT REFERENCES users(id));
            ALTER TABLE posts ADD CONSTRAINT fk_posts_author FOREIGN KEY (author_id) REFERENCES users(id);
            """;

        Assert.Single(Parse(sql, "posts").ForeignKeys);
    }

    [Fact]
    public void Alter_UnknownTableOrColumn_IsIgnored()
    {
        var sql = """
            CREATE TABLE users (id SERIAL PRIMARY KEY);
            CREATE TABLE posts (id SERIAL PRIMARY KEY, author_id INT);
            ALTER TABLE missing ADD CONSTRAINT fk_a FOREIGN KEY (author_id) REFERENCES users(id);
            ALTER TABLE posts ADD CONSTRAINT fk_b FOREIGN KEY (no_such_col) REFERENCES users(id);
            """;

        Assert.Empty(Parse(sql, "posts").ForeignKeys);
    }

    // ---------- Q-43: несколько клауз в одном ALTER ----------

    [Fact]
    public void MultiAlter_TaskMeeting_BothFksParsed()
    {
        // Текст ALTER — 1:1 из Template_v1_migration_Core.sql (task.meeting).
        var sql = FileTable + """

            CREATE TABLE task.meeting (
                id BIGSERIAL PRIMARY KEY,
                title TEXT NOT NULL,
                video_file_id BIGINT NULL,
                audio_file_id BIGINT NULL
            );
            ALTER TABLE task.meeting
                ADD CONSTRAINT fk_meeting_video_file FOREIGN KEY (video_file_id) REFERENCES fs.file(id),
                ADD CONSTRAINT fk_meeting_audio_file FOREIGN KEY (audio_file_id) REFERENCES fs.file(id);
            """;

        var meeting = Parse(sql, "task.meeting");

        Assert.Equal(2, meeting.ForeignKeys.Count);
        AssertFk(meeting, "video_file_id", "fs.file", "id", "fk_meeting_video_file");
        AssertFk(meeting, "audio_file_id", "fs.file", "id", "fk_meeting_audio_file");
    }

    [Fact]
    public void MultiAlter_CustomSvgIcon_BothFksParsed()
    {
        // Текст ALTER — 1:1 из Template_v1_migration_Core.sql (sys.custom_svg_icon).
        var sql = EmployeeTable + """

            CREATE TABLE sys.custom_svg_icon (
                id BIGSERIAL PRIMARY KEY,
                svg TEXT NOT NULL,
                created_by BIGINT NULL,
                updated_by BIGINT NULL
            );
            ALTER TABLE sys.custom_svg_icon
                ADD CONSTRAINT fk_custom_svg_icon_created_by FOREIGN KEY (created_by) REFERENCES org.employee(id),
                ADD CONSTRAINT fk_custom_svg_icon_updated_by FOREIGN KEY (updated_by) REFERENCES org.employee(id);
            """;

        var icon = Parse(sql, "sys.custom_svg_icon");

        Assert.Equal(2, icon.ForeignKeys.Count);
        AssertFk(icon, "created_by", "org.employee", "id", "fk_custom_svg_icon_created_by");
        AssertFk(icon, "updated_by", "org.employee", "id", "fk_custom_svg_icon_updated_by");
    }

    [Fact]
    public void MultiAlter_NonFkClauses_DoNotBreakFkClauses()
    {
        var sql = FileTable + """

            CREATE TABLE task.meeting (
                id BIGSERIAL PRIMARY KEY,
                code TEXT NOT NULL,
                status INT NOT NULL,
                video_file_id BIGINT NULL,
                audio_file_id BIGINT NULL
            );
            ALTER TABLE task.meeting
                ADD CONSTRAINT uq_meeting_code UNIQUE (code, status),
                ADD CONSTRAINT fk_meeting_video_file FOREIGN KEY (video_file_id) REFERENCES fs.file(id),
                ADD CONSTRAINT ck_meeting_status CHECK (status IN (1, 2, 3) AND code <> ';,'),
                ADD CONSTRAINT fk_meeting_audio_file FOREIGN KEY (audio_file_id) REFERENCES fs.file(id);
            """;

        var meeting = Parse(sql, "task.meeting");

        Assert.Equal(2, meeting.ForeignKeys.Count);
        AssertFk(meeting, "video_file_id", "fs.file", "id", "fk_meeting_video_file");
        AssertFk(meeting, "audio_file_id", "fs.file", "id", "fk_meeting_audio_file");
        Assert.False(meeting.Columns.Single(c => c.Name == "code").IsForeignKey);
    }

    [Fact]
    public void MultiAlter_CompositeFkClause_IsSkipped_NeighbourParsed()
    {
        var sql = FileTable + """

            CREATE TABLE task.meeting (
                id BIGSERIAL PRIMARY KEY,
                a BIGINT NULL,
                b BIGINT NULL,
                video_file_id BIGINT NULL
            );
            ALTER TABLE task.meeting
                ADD CONSTRAINT fk_meeting_ab FOREIGN KEY (a, b) REFERENCES fs.file(id, name),
                ADD CONSTRAINT fk_meeting_video_file FOREIGN KEY (video_file_id) REFERENCES fs.file(id);
            """;

        var meeting = Parse(sql, "task.meeting");

        AssertFk(meeting, "video_file_id", "fs.file", "id", "fk_meeting_video_file");
        Assert.Single(meeting.ForeignKeys);
    }

    [Fact]
    public void MultiAlter_SeveralStatements_EachParsed()
    {
        var sql = FileTable + EmployeeTable + """

            CREATE TABLE task.meeting (
                id BIGSERIAL PRIMARY KEY,
                owner_id BIGINT NOT NULL,
                video_file_id BIGINT NULL,
                audio_file_id BIGINT NULL
            );
            ALTER TABLE task.meeting ADD CONSTRAINT fk_meeting_owner FOREIGN KEY (owner_id) REFERENCES org.employee(id);
            ALTER TABLE task.meeting
                ADD CONSTRAINT fk_meeting_video_file FOREIGN KEY (video_file_id) REFERENCES fs.file(id),
                ADD CONSTRAINT fk_meeting_audio_file FOREIGN KEY (audio_file_id) REFERENCES fs.file(id);
            """;

        var meeting = Parse(sql, "task.meeting");

        Assert.Equal(3, meeting.ForeignKeys.Count);
        AssertFk(meeting, "owner_id", "org.employee", "id", "fk_meeting_owner");
        AssertFk(meeting, "video_file_id", "fs.file", "id", "fk_meeting_video_file");
        AssertFk(meeting, "audio_file_id", "fs.file", "id", "fk_meeting_audio_file");
    }

    // ---------- варианты синтаксиса клаузы (до правки не поддерживались — FK терялся) ----------

    [Fact]
    public void Alter_OnDeleteAction_IsParsed()
    {
        var sql = FileTable + """

            CREATE TABLE task.meeting (
                id BIGSERIAL PRIMARY KEY,
                video_file_id BIGINT NULL,
                audio_file_id BIGINT NULL
            );
            ALTER TABLE task.meeting ADD CONSTRAINT fk_meeting_video_file
                FOREIGN KEY (video_file_id) REFERENCES fs.file(id) ON DELETE SET NULL;
            ALTER TABLE task.meeting
                ADD CONSTRAINT fk_meeting_audio_file FOREIGN KEY (audio_file_id) REFERENCES fs.file(id) ON DELETE CASCADE ON UPDATE NO ACTION,
                ADD CONSTRAINT uq_meeting_audio UNIQUE (audio_file_id);
            """;

        var meeting = Parse(sql, "task.meeting");

        AssertFk(meeting, "video_file_id", "fs.file", "id", "fk_meeting_video_file");
        AssertFk(meeting, "audio_file_id", "fs.file", "id", "fk_meeting_audio_file");
    }

    [Fact]
    public void Alter_Only_IsParsed()
    {
        var sql = FileTable + """

            CREATE TABLE task.meeting (
                id BIGSERIAL PRIMARY KEY,
                video_file_id BIGINT NULL
            );
            ALTER TABLE ONLY task.meeting
                ADD CONSTRAINT fk_meeting_video_file FOREIGN KEY (video_file_id) REFERENCES fs.file(id);
            """;

        AssertFk(Parse(sql, "task.meeting"), "video_file_id", "fs.file", "id", "fk_meeting_video_file");
    }

    [Fact]
    public void Alter_UnnamedForeignKey_IsParsed_WithNullConstraintName()
    {
        var sql = FileTable + """

            CREATE TABLE task.meeting (
                id BIGSERIAL PRIMARY KEY,
                video_file_id BIGINT NULL,
                audio_file_id BIGINT NULL
            );
            ALTER TABLE task.meeting
                ADD FOREIGN KEY (video_file_id) REFERENCES fs.file(id),
                ADD CONSTRAINT fk_meeting_audio_file FOREIGN KEY (audio_file_id) REFERENCES fs.file(id);
            """;

        var meeting = Parse(sql, "task.meeting");

        AssertFk(meeting, "video_file_id", "fs.file", "id", null);
        AssertFk(meeting, "audio_file_id", "fs.file", "id", "fk_meeting_audio_file");
    }

    [Fact]
    public void Alter_IfExists_IsParsed()
    {
        var sql = FileTable + """

            CREATE TABLE task.meeting (
                id BIGSERIAL PRIMARY KEY,
                video_file_id BIGINT NULL,
                audio_file_id BIGINT NULL
            );
            ALTER TABLE IF EXISTS task.meeting
                ADD CONSTRAINT fk_meeting_video_file FOREIGN KEY (video_file_id) REFERENCES fs.file(id);
            ALTER TABLE IF EXISTS ONLY task.meeting
                ADD CONSTRAINT fk_meeting_audio_file FOREIGN KEY (audio_file_id) REFERENCES fs.file(id);
            """;

        var meeting = Parse(sql, "task.meeting");

        AssertFk(meeting, "video_file_id", "fs.file", "id", "fk_meeting_video_file");
        AssertFk(meeting, "audio_file_id", "fs.file", "id", "fk_meeting_audio_file");
    }

    [Fact]
    public void Alter_LastStatementWithoutSemicolonAtEof_IsParsed()
    {
        var sql = FileTable + """

            CREATE TABLE task.meeting (
                id BIGSERIAL PRIMARY KEY,
                video_file_id BIGINT NULL,
                audio_file_id BIGINT NULL
            );
            ALTER TABLE task.meeting
                ADD CONSTRAINT fk_meeting_video_file FOREIGN KEY (video_file_id) REFERENCES fs.file(id),
                ADD CONSTRAINT fk_meeting_audio_file FOREIGN KEY (audio_file_id) REFERENCES fs.file(id)

            """;

        var meeting = Parse(sql, "task.meeting");

        AssertFk(meeting, "video_file_id", "fs.file", "id", "fk_meeting_video_file");
        AssertFk(meeting, "audio_file_id", "fs.file", "id", "fk_meeting_audio_file");
    }

    [Fact]
    public void Alter_AtVeryStartOfText_IsParsed()
    {
        // ALTER — первый оператор текста (без предшествующей `;`); таблицы объявлены ниже.
        var sql = "ALTER TABLE task.meeting ADD CONSTRAINT fk_meeting_video_file FOREIGN KEY (video_file_id) REFERENCES fs.file(id);\n"
                  + FileTable + """

            CREATE TABLE task.meeting (
                id BIGSERIAL PRIMARY KEY,
                video_file_id BIGINT NULL
            );
            """;

        AssertFk(Parse(sql, "task.meeting"), "video_file_id", "fs.file", "id", "fk_meeting_video_file");
    }

    [Fact]
    public void Alter_CommentsWithSemicolonsAndCommas_DoNotBreakClauses()
    {
        var sql = FileTable + """

            CREATE TABLE task.meeting (
                id BIGSERIAL PRIMARY KEY,
                video_file_id BIGINT NULL,
                audio_file_id BIGINT NULL
            );
            ALTER TABLE task.meeting
                -- video; audio, both -> fs.file
                ADD CONSTRAINT fk_meeting_video_file FOREIGN KEY (video_file_id) /* a; b, c */ REFERENCES fs.file(id), /* next; one, */
                ADD CONSTRAINT fk_meeting_audio_file FOREIGN KEY (audio_file_id) REFERENCES fs.file(id); -- tail; x, y
            """;

        var meeting = Parse(sql, "task.meeting");

        AssertFk(meeting, "video_file_id", "fs.file", "id", "fk_meeting_video_file");
        AssertFk(meeting, "audio_file_id", "fs.file", "id", "fk_meeting_audio_file");
    }

    // ---------- Q-45: ALTER TABLE матчится только в начале оператора ----------

    private const string UsersPosts = """
        CREATE TABLE users (id SERIAL PRIMARY KEY);
        CREATE TABLE posts (id SERIAL PRIMARY KEY, author_id INT, note TEXT);

        """;

    [Fact]
    public void AlterInsideStringLiteral_DoesNotSwallowFollowingFkAlter()
    {
        // Сценарий ревьюера: матч, начатый внутри литерала EXECUTE '...', инвертировал чётность
        // кавычек и проглатывал следующий FK-ALTER до `;` внутри 'Posts; main'.
        var sql = UsersPosts + """
            DO $$ BEGIN EXECUTE 'ALTER TABLE posts ADD COLUMN z INT'; END $$;
            ALTER TABLE posts ADD CONSTRAINT fk_posts_author FOREIGN KEY (author_id) REFERENCES users(id);
            COMMENT ON TABLE posts IS 'Posts; main';
            """;

        AssertFk(Parse(sql, "posts"), "author_id", "users", "id", "fk_posts_author");
    }

    [Theory]
    [InlineData(@"E'don\'t'")]
    [InlineData(@"E'don\'t ALTER TABLE posts ADD x'")]
    public void EscapeStrings_AroundFkAlter_DoNotLoseFk(string literal)
    {
        var sql = UsersPosts +
                  $"COMMENT ON TABLE posts IS {literal};\n" +
                  "ALTER TABLE posts ADD CONSTRAINT fk_posts_author FOREIGN KEY (author_id) REFERENCES users(id);\n" +
                  $"COMMENT ON COLUMN posts.note IS {literal};\n";

        AssertFk(Parse(sql, "posts"), "author_id", "users", "id", "fk_posts_author");
    }

    // ---------- Q-45 review: ALTER с несбалансированной кавычкой не поглощает соседей ----------

    private const string FkAlter =
        "ALTER TABLE posts ADD CONSTRAINT fk_posts_author FOREIGN KEY (author_id) REFERENCES users(id);\n";

    [Theory]
    // E-строка с \' внутри тела ALTER, затем литерал в COMMENT
    [InlineData(@"ALTER TABLE posts ALTER COLUMN note SET DEFAULT E'don\'t';" + "\n", "COMMENT ON TABLE posts IS 'p';\n")]
    // '--' внутри литерала: глобальный strip `--` оставляет одиночную '
    [InlineData("ALTER TABLE posts ADD CONSTRAINT ck_note CHECK (note <> '--');\n", "")]
    // '--' в двух CHECK по обе стороны: обрезанные кавычки «закрывают» друг друга через FK-ALTER
    [InlineData("ALTER TABLE posts ADD CONSTRAINT ck_a CHECK (note <> '--');\n",
                "ALTER TABLE posts ADD CONSTRAINT ck_b CHECK (note <> '--');\n")]
    // dollar-quoted строка с апострофом
    [InlineData("ALTER TABLE posts ALTER COLUMN note SET DEFAULT $$it's$$;\n", "")]
    public void UnbalancedQuoteInNeighbourAlter_DoesNotSwallowFkAlter(string before, string after)
    {
        var sql = UsersPosts + before + FkAlter + after;

        AssertFk(Parse(sql, "posts"), "author_id", "users", "id", "fk_posts_author");
    }

    // ---------- Q-45: линейное время на патологическом входе ----------

    // Порог 10 с — ловим квадратичность (десятки секунд и больше), а не меряем миллисекунды.
    private static readonly TimeSpan PerfLimit = TimeSpan.FromSeconds(10);

    [Theory]
    [InlineData(5000, "ALTER TABLE posts ADD CONSTRAINT fk_{0} FOREIGN KEY (author_id) REFERENCES users(id)")]
    [InlineData(3000, "ALTER TABLE posts ADD CONSTRAINT ck_{0} CHECK (note <> 'x)")]
    // массовые отбраковки ALTER с непонятыми литералами (Q-49: регион до следующего старта) не дают квадратичности
    [InlineData(3000, @"ALTER TABLE posts ALTER COLUMN note SET DEFAULT E'don\'t';")]
    [InlineData(3000, "ALTER TABLE posts ADD CONSTRAINT ck_{0} CHECK (note <> '--');")]
    public void PathologicalInput_ParsesUnderLimit(int lines, string lineFormat)
    {
        SqlParser.ParsePostgresCreateTableScript(UsersPosts); // прогрев JIT/кэша регэкспов

        var sb = new System.Text.StringBuilder(UsersPosts);
        for (var i = 0; i < lines; i++)
            sb.AppendLine(string.Format(lineFormat, i));
        var sql = sb.ToString();

        var sw = System.Diagnostics.Stopwatch.StartNew();
        SqlParser.ParsePostgresCreateTableScript(sql);
        sw.Stop();

        Assert.True(sw.Elapsed < PerfLimit, $"parse took {sw.Elapsed.TotalMilliseconds:F0} ms");
    }

    [Fact]
    public void PathologicalCreateTable_FailsWithControlledTimeoutError()
    {
        // 5000 CREATE TABLE без `);`: backtracking-регэксп CREATE (Q-45 review: обычный движок + matchTimeout)
        // перебирал бы десятки секунд и больше → ожидаем понятную ошибку разбора по таймауту, а не зависание.
        var sb = new System.Text.StringBuilder();
        for (var i = 0; i < 5000; i++)
            sb.AppendLine($"CREATE TABLE t_{i} (id int,");
        var sql = sb.ToString();

        var sw = System.Diagnostics.Stopwatch.StartNew();
        var ex = Assert.Throws<InvalidOperationException>(() => SqlParser.ParsePostgresCreateTableScript(sql));
        sw.Stop();

        Assert.IsType<System.Text.RegularExpressions.RegexMatchTimeoutException>(ex.InnerException);
        Assert.Contains("CREATE TABLE", ex.Message);
        Assert.True(sw.Elapsed < PerfLimit, $"timeout took {sw.Elapsed.TotalMilliseconds:F0} ms");
    }
}
