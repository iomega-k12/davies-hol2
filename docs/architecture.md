# Insurance SQL agent: architecture and flow

## Architecture

Solid arrows are calls made while you chat. Dotted arrows are setup and configuration.

```mermaid
flowchart TB
    user(["Insurance staff"])

    subgraph app["Console app (.NET, file-based)"]
        program["program.cs<br/>chat loop, streaming, session"]
        main["InsuranceAgent<br/>chooses which function to call"]

        subgraph functions["Seven .NET functions"]
            customerTools["CustomerTools<br/>FindCustomers"]
            policyTools["PolicyTools<br/>GetCustomerPolicies<br/>GetPolicyDetails<br/>GetExpiringPolicies"]
            claimTools["ClaimTools<br/>GetClaimDetails<br/>GetPolicyClaims<br/>SearchClaims"]
        end

        subgraph generated["Generated SQL, only if no function fits"]
            sqlTool["SqlQueryTool<br/>QueryWithGeneratedSql"]
            writer["SqlWriterAgent<br/>question to typed GeneratedSql"]
            guard["SqlGuard<br/>exactly one SELECT"]
        end

        ef["InsuranceDbContext<br/>EF Core"]
    end

    openai["Azure OpenAI<br/>Responses API"]

    subgraph docker["Docker container: insurance-sql"]
        db[("InsuranceDemo<br/>Customers, Policies, Claims")]
    end

    env[".env<br/>keys, passwords, connection string"]
    init["initialize-db.ps1"]
    scripts["01_schema.sql<br/>02_seed.sql<br/>03_reader_login.sql"]

    user <-->|"question / streamed answer"| program
    program --> main
    main <--> openai
    main --> customerTools & policyTools & claimTools
    main --> sqlTool
    sqlTool -->|"1. generate"| writer
    writer <--> openai
    sqlTool -->|"2. check"| guard
    sqlTool -->|"3. run, 50 rows, 15 s"| ef
    customerTools & policyTools & claimTools --> ef
    ef -->|"read-only login"| db

    env -.-> program
    init -.->|"creates missing passwords"| env
    init -.->|"creates or starts"| docker
    init -.->|"runs in order"| scripts
    scripts -.->|"admin login"| db
```

## Sequence: one question

```mermaid
sequenceDiagram
    autonumber
    actor User
    participant App as program.cs
    participant Agent as InsuranceAgent
    participant LLM as Azure OpenAI
    participant Tools as .NET functions
    participant SqlTool as SqlQueryTool
    participant Writer as SqlWriterAgent
    participant Guard as SqlGuard
    participant DB as SQL Server

    User->>App: Type a question
    App->>Agent: RunStreamingAsync(question, session)
    Agent->>LLM: Question, instructions and function list

    alt A specific function fits
        LLM-->>Agent: Function call with arguments
        Agent-->>App: Show the function call
        Agent->>Tools: Call the function
        Tools->>DB: EF Core query (read-only login)
        DB-->>Tools: Rows
        Tools-->>Agent: Typed result
        Agent->>LLM: Function result
    else No function fits
        LLM-->>Agent: Call QueryWithGeneratedSql
        Agent-->>App: Show the function call
        Agent->>SqlTool: Question
        SqlTool->>Writer: RunAsync of GeneratedSql
        Writer->>LLM: Question and table definitions
        LLM-->>Writer: Statement, explanation, tables used
        Writer-->>SqlTool: Typed GeneratedSql
        opt A statement was generated
            SqlTool->>User: Show the SQL in the console
            SqlTool->>Guard: Check for exactly one SELECT
            Guard-->>SqlTool: Allowed, or the reason it was rejected
            opt Allowed
                SqlTool->>DB: Run (read-only login, 15 s, 50 rows)
                DB-->>SqlTool: Rows or an error
            end
        end
        SqlTool-->>Agent: Typed SqlQueryResult, with rows or an error
        Agent->>LLM: Function result
        Note over Agent,LLM: Told to report errors, not retry
    else No data needed, for example a delete request
        Note over Agent,LLM: No function is called
    end

    LLM-->>Agent: Answer text, streamed
    Agent-->>App: Streamed updates
    App-->>User: Answer appears as it is written
```

The model can call several functions for one question. The session carries earlier questions and answers, so
follow-ups such as "what policies does the first one have?" work.
