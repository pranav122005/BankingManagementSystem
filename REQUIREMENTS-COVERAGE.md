# Cooperative banking brochure — implementation coverage

This matrix maps the brochure features to the current source project. “Implemented” means there is a local application workflow and persistent SQLite record. It does not mean a regulator, bank auditor or external service provider has certified the workflow.

| Brochure area / requirement | Coverage in this package | Notes / boundary |
|---|---|---|
| Share transfer, share class, share certificate | Implemented | Classes, purchases/redemptions, certificates and reviewed transfers |
| Share register / certificate print | Implemented | Register, dedicated bilingual CSV and printable certificate layout; certificate wording still requires legal/bye-law approval |
| Dividend declaration and payment | Implemented | Eligible share holdings, payable journal and credit to active savings account |
| Member profile / profession / PIN / voter register | Implemented | Profession-wise, PIN-wise and voter-eligible report filters |
| Employee information | Implemented | Employee master and branch assignment |
| Payroll calculation and salary slips | Partial | Fixed components, PF/professional tax, payslip and print; no attendance/complete statutory payroll rules |
| Leave register | Implemented | Leave apply, manager review and register export |
| Member/account transactions | Implemented | Deposit, withdrawal, transfer and eligible reversals |
| Account opening / status | Implemented | Savings, Current, RD and FD records; no external KYC validation |
| Passbook information | Partial | Browser-printable account statement; not a hardware passbook-printer integration |
| Cheque book issue | Implemented | Number range validation and overlap protection |
| Cheque payment stop | Implemented | Active stop instructions prevent cheque payment |
| Cheque clearing / payment posting | Partial | Local cheque presentment/payment record and balanced journal; no clearing-house integration |
| Service charges posting | Implemented | Configurable fixed/percentage rules and posting register |
| Standing instructions | Implemented | Daily/weekly/monthly scheduler while app process is online; not a distributed production scheduler |
| Daily savings collection | Implemented | Local collection capture and transaction/journal posting |
| Agent commission | Implemented | Commission calculation from collected records and payable journal |
| Savings / FD / RD interest | Partial | Daily pro-rata simple interest and maturity/renewal controls; no tiered compounding/TDS engine |
| Loan interest / EMI | Partial | Reducing-balance schedule and installment interest/principal split; no penalty, restructuring or certified NPA calculation |
| Loan classification / comparison | Partial | Generic overdue days, >90-day indicator and comparison report; not a statutory classification |
| Journal book / general ledger | Implemented | Chart of accounts, journal entries/lines, balanced posting validation |
| Cashbook / daybook | Implemented | Cash/bank control account export from posted journals |
| Account ledger / member statement | Implemented | Member account sub-ledger and printable statement |
| Trial balance | Implemented | Aggregated debit/credit balances from posted journals |
| Balance sheet / profit & loss | Partial | Account-type classifications from posted journals; presentation and retained-earnings close need accountant review |
| Branch register / branch-wise MIS | Partial | Branch master, line-level branch tags, branch trial balance and branch transfer register; not a complete consolidated branch close |
| Inter-branch accounting | Partial | Due-from/due-to clearing journal and transfer register; settlement/reconciliation still needs operations control |
| Investment register / interest | Implemented | Local holding, accrual and redemption posting |
| Form I / Form J / RBI / cooperative statutory formats | Not complete | Exports explicitly marked template-only; official schema and filing not implemented |
| Marathi and English reports | Partial | English/Marathi column headings for selected CSV reports; not full translation of all values/screens/templates |
| NEFT / RTGS / IMPS | Not connected | Sandbox queue only; requires bank/NPCI/provider integration and certification |
| ATM / internet / telebanking | Not connected | UI queue/device records only; no live channel transaction endpoint |
| Daily collection machine / biometric device | Not connected | Device registry only; hardware protocol and vendor testing required |
| Windows based / office use | Partial | ASP.NET Core web app runs on Windows and other platforms; it is not a native Windows desktop application |
| Staff training / user guide | Partial | In-app operational notes; formal role-specific training manuals still required |

## Production acceptance gates

Before live cooperative-bank use, complete and independently verify: statutory account mapping and opening balances; full double-entry accounting policy and financial statement close; bank/cash reconciliation; maker-checker workflows and limits; KYC/AML and privacy controls; encryption/key management; penetration testing; external rail certification; hardware/provider integration; disaster recovery; official Marathi/English statutory templates; audit sign-off; and jurisdiction-specific legal/regulatory approval.
