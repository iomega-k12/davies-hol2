USE InsuranceDemo;
GO

SET NOCOUNT ON;
SET XACT_ABORT ON;

IF EXISTS (SELECT 1 FROM dbo.Customers)
BEGIN
    PRINT 'Data already exists; sample data not loaded.';
    RETURN;
END;

-- Dates are offsets in days from today, so some policies are always about to expire.
DECLARE @Today date = CAST(GETDATE() AS date);

BEGIN TRANSACTION;

INSERT INTO dbo.Customers (CustomerNumber, FullName, Email, Phone, City, DateOfBirth)
VALUES
    ('CUS-1001', 'Asha Verma',      'asha.verma@example.com',      '07700 900101', 'London',     '1988-04-12'),
    ('CUS-1002', 'Daniel Okoro',    'daniel.okoro@example.com',    '07700 900102', 'Cambridge',  '1979-09-30'),
    ('CUS-1003', 'Emily Carter',    'emily.carter@example.com',    '07700 900103', 'Manchester', '1992-01-22'),
    ('CUS-1004', 'Liam Walsh',      'liam.walsh@example.com',      '07700 900104', 'Leeds',      '1985-07-08'),
    ('CUS-1005', 'Priya Nair',      'priya.nair@example.com',      '07700 900105', 'Birmingham', '1990-11-17'),
    ('CUS-1006', 'Tomasz Kowalski', 'tomasz.kowalski@example.com', '07700 900106', 'Bristol',    '1974-03-05'),
    ('CUS-1007', 'Grace Bennett',   'grace.bennett@example.com',   '07700 900107', 'Manchester', '1968-12-01'),
    ('CUS-1008', 'Omar Farouk',     'omar.farouk@example.com',     '07700 900108', 'London',     '1995-06-26'),
    ('CUS-1009', 'Sofia Rossi',     'sofia.rossi@example.com',     '07700 900109', 'Edinburgh',  '1982-02-14'),
    ('CUS-1010', 'Henry Clarke',    'henry.clarke@example.com',    '07700 900110', 'Cambridge',  '1999-08-19');

INSERT INTO dbo.Policies
    (PolicyNumber, CustomerId, PolicyType, StartDate, EndDate, AnnualPremium, CoverageLimit, Status)
SELECT v.PolicyNumber, c.CustomerId, v.PolicyType,
       DATEADD(day, v.StartOffset, @Today), DATEADD(day, v.EndOffset, @Today),
       v.AnnualPremium, v.CoverageLimit, v.Status
FROM (VALUES
    ('POL-1001', 'CUS-1001', 'Travel',    -340,   25,  180.00,   10000.00, 'Active'),
    ('POL-1002', 'CUS-1001', 'Property',  -200,  165,  420.00,  250000.00, 'Active'),
    ('POL-1003', 'CUS-1002', 'Motor',     -355,   10,  640.00,   30000.00, 'Active'),
    ('POL-1004', 'CUS-1002', 'Property',  -500, -135,  390.00,  200000.00, 'Expired'),
    ('POL-1005', 'CUS-1003', 'Motor',     -100,  265,  710.00,   35000.00, 'Active'),
    ('POL-1006', 'CUS-1003', 'Liability', -320,   45,  950.00, 1000000.00, 'Active'),
    ('POL-1007', 'CUS-1004', 'Property',   -60,  305,  460.00,  300000.00, 'Active'),
    ('POL-1008', 'CUS-1005', 'Motor',     -345,   20,  580.00,   25000.00, 'Active'),
    ('POL-1009', 'CUS-1005', 'Travel',    -250,  115,  150.00,    8000.00, 'Cancelled'),
    ('POL-1010', 'CUS-1006', 'Liability', -150,  215, 1100.00, 2000000.00, 'Active'),
    ('POL-1011', 'CUS-1007', 'Motor',     -400,  -35,  520.00,   20000.00, 'Expired'),
    ('POL-1012', 'CUS-1007', 'Property',   -30,  335,  410.00,  220000.00, 'Active'),
    ('POL-1013', 'CUS-1008', 'Travel',    -290,   75,  210.00,   15000.00, 'Active'),
    ('POL-1014', 'CUS-1008', 'Motor',     -180,  185,  890.00,   28000.00, 'Active'),
    ('POL-1015', 'CUS-1009', 'Property',  -335,   30,  370.00,  180000.00, 'Active')
) AS v (PolicyNumber, CustomerNumber, PolicyType, StartOffset, EndOffset, AnnualPremium, CoverageLimit, Status)
JOIN dbo.Customers AS c ON c.CustomerNumber = v.CustomerNumber
ORDER BY v.PolicyNumber;

INSERT INTO dbo.Claims
    (ClaimNumber, PolicyId, IncidentDate, ReportedDate, Description, ClaimedAmount, ApprovedAmount, Status)
SELECT v.ClaimNumber, p.PolicyId,
       DATEADD(day, v.IncidentOffset, @Today), DATEADD(day, v.ReportedOffset, @Today),
       v.Description, v.ClaimedAmount, v.ApprovedAmount, v.Status
FROM (VALUES
    ('CLM-1001', 'POL-1003',  -20,  -19, 'Hit from behind at traffic lights; bumper and boot damaged',  2400.00, NULL,    'InReview'),
    ('CLM-1002', 'POL-1003', -210, -209, 'Windscreen cracked by a stone',                                450.00,  450.00, 'Paid'),
    ('CLM-1003', 'POL-1001',  -15,  -12, 'Suitcase lost on a flight to Lisbon',                         1200.00, NULL,    'Submitted'),
    ('CLM-1004', 'POL-1001', -190, -185, 'Trip cancelled because of illness',                           1800.00, 1500.00, 'Paid'),
    ('CLM-1005', 'POL-1002',  -45,  -44, 'Burst pipe under the kitchen sink damaged the floor',         5200.00, 4800.00, 'Approved'),
    ('CLM-1006', 'POL-1004', -300, -298, 'Storm damage to roof tiles',                                  3600.00, 3600.00, 'Paid'),
    ('CLM-1007', 'POL-1004', -160, -155, 'Contents stolen from garden shed',                             900.00, NULL,    'Rejected'),
    ('CLM-1008', 'POL-1005',  -70,  -70, 'Parked car hit overnight by an unknown driver',               3100.00, 2900.00, 'Paid'),
    ('CLM-1009', 'POL-1005',   -8,   -7, 'Door and mirror scraped in a car park',                        750.00, NULL,    'Submitted'),
    ('CLM-1010', 'POL-1006', -120, -110, 'Visitor slipped near a shop entrance',                        8500.00, NULL,    'InReview'),
    ('CLM-1011', 'POL-1007',  -25,  -24, 'Kitchen fire damaged units and a wall',                      12500.00, NULL,    'InReview'),
    ('CLM-1012', 'POL-1008', -140, -139, 'Collision with a bollard',                                    1650.00, 1400.00, 'Paid'),
    ('CLM-1013', 'POL-1008',  -30,  -28, 'Catalytic converter stolen',                                  1900.00, 1900.00, 'Approved'),
    ('CLM-1014', 'POL-1009', -220, -215, 'Missed connecting flight',                                     600.00, NULL,    'Rejected'),
    ('CLM-1015', 'POL-1010',  -90,  -85, 'Client property damaged during repair work',                  4300.00, 4000.00, 'Approved'),
    ('CLM-1016', 'POL-1011', -250, -248, 'Car damaged by flood water',                                  7800.00, 7000.00, 'Paid'),
    ('CLM-1017', 'POL-1012',  -10,   -9, 'Fence blown down in high winds',                              1100.00, NULL,    'Submitted'),
    ('CLM-1018', 'POL-1013',  -60,  -55, 'Medical treatment while abroad',                              3400.00, 3400.00, 'Paid'),
    ('CLM-1019', 'POL-1014',  -35,  -34, 'Collision at a roundabout',                                   5600.00, NULL,    'InReview'),
    ('CLM-1020', 'POL-1015',  -75,  -73, 'Water leak from the flat above',                              2700.00, 2500.00, 'Paid')
) AS v (ClaimNumber, PolicyNumber, IncidentOffset, ReportedOffset, Description, ClaimedAmount, ApprovedAmount, Status)
JOIN dbo.Policies AS p ON p.PolicyNumber = v.PolicyNumber
ORDER BY v.ClaimNumber;

COMMIT TRANSACTION;

PRINT 'Sample data loaded.';
GO
