// Extracted from Streamer.bot 1.1.5 action: CatchGame - Setup Player Data
// Action ID: 63dd4d12-8c42-4cf4-9ef7-bbd722d89718
// Sub-action index: 0
// This is the decoded embedded C# source; runtime behavior is unchanged by extraction.

using System;
using System.IO;
using System.Globalization;
using System.Text;
using Newtonsoft.Json.Linq;

public class CPHInline
{
    private const string HeadModeratorGroup = "CatchGame - Head Moderators";

    // Exact default config supplied for this game build. It is only used when creating a new
    // config.json or filling missing properties in an existing config; saved values win.
    private const string DefaultConfigBase64 = "eyJnYW1lTmFtZSI6IlR3aXRjaENhdGNoR2FtZSIsInZlcnNpb24iOiIxLjAiLCJzZXR0aW5ncyI6eyJlbmFibGVkIjp0cnVlLCJkYWlseVRyYWl0UmVzZXRUaW1lIjoiMDA6MDAiLCJkYWlseVRyYWl0UmVzZXRUaW1lem9uZSI6IkFtZXJpY2EvVG9yb250byIsIm1heEJhY2t1cHMiOjV9LCJjYXRjaCI6eyJiYXNlQ2hhbmNlUGVyY2VudCI6OTAsImRpZmZpY3VsdHlDb2VmZmljaWVudCI6MC4wMzQyNiwiZGlmZmljdWx0eUZvcm11bGEiOiI5MCAvICgxICsgMC4wMzQyNiAqIChkaWZmaWN1bHR5IC0gMSkpIiwiZGlmZmljdWx0eU11bHRpcGxpZXJzIjp7IkZvbGxvd2VyIjoxLCJWSVAiOjEuMzUsIlRpZXIxU3Vic2NyaWJlciI6MS43NSwiVGllcjJTdWJzY3JpYmVyIjoyLjEsIlRpZXIzU3Vic2NyaWJlciI6Mi41LCJNb2RlcmF0b3IiOjMsIkhlYWRNb2RlcmF0b3IiOjcsIkJyb2FkY2FzdGVyIjo5fX0sIndhdGNodGltZSI6eyJmb3JtdWxhIjoiMSArICgxLjUgLyBsb2cyKDExKSkgKiBsb2cyKDEgKyBob3VycyAvIDEwMCkiLCJzY2FsZSI6MS41LCJkaXZpc29yIjoxMDAsIm1pbGVzdG9uZXMiOlt7ImhvdXJzIjowLCJtdWx0aXBsaWVyIjoxfSx7ImhvdXJzIjoxMCwibXVsdGlwbGllciI6MS4wNn0seyJob3VycyI6MjUsIm11bHRpcGxpZXIiOjEuMTR9LHsiaG91cnMiOjUwLCJtdWx0aXBsaWVyIjoxLjI2fSx7ImhvdXJzIjoxMDAsIm11bHRpcGxpZXIiOjEuNDN9LHsiaG91cnMiOjI1MCwibXVsdGlwbGllciI6MS43NH0seyJob3VycyI6NTAwLCJtdWx0aXBsaWVyIjoyLjA4fSx7ImhvdXJzIjo3NTAsIm11bHRpcGxpZXIiOjIuMzJ9LHsiaG91cnMiOjEwMDAsIm11bHRpcGxpZXIiOjIuNX0seyJob3VycyI6MTUwMCwibXVsdGlwbGllciI6Mi43N30seyJob3VycyI6MjAwMCwibXVsdGlwbGllciI6Mi45N30seyJob3VycyI6MzAwMCwibXVsdGlwbGllciI6My4yNH0seyJob3VycyI6NTAwMCwibXVsdGlwbGllciI6My42M30seyJob3VycyI6MTAwMDAsIm11bHRpcGxpZXIiOjQuMTd9XSwiaGlzdG9yaWNhbEltcG9ydCI6eyJlbmFibGVkIjpmYWxzZSwiZHJ5UnVuIjp0cnVlLCJtYXhIb3Vyc1BlclZpZXdlciI6NDAwfX0sImZvbGxvd0FnZSI6W3sibW9udGhzIjowLCJtdWx0aXBsaWVyIjoxfSx7Im1vbnRocyI6MywibXVsdGlwbGllciI6MS4xNX0seyJtb250aHMiOjYsIm11bHRpcGxpZXIiOjEuMzV9LHsibW9udGhzIjo5LCJtdWx0aXBsaWVyIjoxLjZ9LHsibW9udGhzIjoxMiwibXVsdGlwbGllciI6MS44NX0seyJtb250aHMiOjE4LCJtdWx0aXBsaWVyIjoyLjE1fSx7Im1vbnRocyI6MjQsIm11bHRpcGxpZXIiOjIuNX0seyJtb250aHMiOjM2LCJtdWx0aXBsaWVyIjoyLjh9LHsibW9udGhzIjo0OCwibXVsdGlwbGllciI6M30seyJtb250aHMiOjYwLCJtdWx0aXBsaWVyIjozLjE1fSx7Im1vbnRocyI6NzIsIm11bHRpcGxpZXIiOjMuMjV9XSwic3Vic2NyaXB0aW9uVGVudXJlIjp7InRpZXJzIjp7IlRpZXIxIjpbeyJtb250aHMiOjAsIm11bHRpcGxpZXIiOjF9LHsibW9udGhzIjoxLCJtdWx0aXBsaWVyIjoxLjE1fSx7Im1vbnRocyI6MywibXVsdGlwbGllciI6MS4zNX0seyJtb250aHMiOjYsIm11bHRpcGxpZXIiOjEuNn0seyJtb250aHMiOjEyLCJtdWx0aXBsaWVyIjoyfSx7Im1vbnRocyI6MjQsIm11bHRpcGxpZXIiOjIuMjV9LHsibW9udGhzIjozNiwibXVsdGlwbGllciI6Mi41fV0sIlRpZXIyIjpbeyJtb250aHMiOjAsIm11bHRpcGxpZXIiOjF9LHsibW9udGhzIjoxLCJtdWx0aXBsaWVyIjoxLjI1fSx7Im1vbnRocyI6MywibXVsdGlwbGllciI6MS41NX0seyJtb250aHMiOjYsIm11bHRpcGxpZXIiOjEuOX0seyJtb250aHMiOjEyLCJtdWx0aXBsaWVyIjoyLjI1fSx7Im1vbnRocyI6MjQsIm11bHRpcGxpZXIiOjIuNzV9LHsibW9udGhzIjozNiwibXVsdGlwbGllciI6My4yNX1dLCJUaWVyMyI6W3sibW9udGhzIjowLCJtdWx0aXBsaWVyIjoxfSx7Im1vbnRocyI6MSwibXVsdGlwbGllciI6MS4zNX0seyJtb250aHMiOjMsIm11bHRpcGxpZXIiOjEuNzV9LHsibW9udGhzIjo2LCJtdWx0aXBsaWVyIjoyLjJ9LHsibW9udGhzIjoxMiwibXVsdGlwbGllciI6Mi42fSx7Im1vbnRocyI6MjQsIm11bHRpcGxpZXIiOjMuMjV9LHsibW9udGhzIjozNiwibXVsdGlwbGllciI6NH1dfX0sIm1vZGVyYXRvclRlbnVyZSI6W3sibW9udGhzIjowLCJtdWx0aXBsaWVyIjoxfSx7Im1vbnRocyI6MSwibXVsdGlwbGllciI6MS4yfSx7Im1vbnRocyI6MywibXVsdGlwbGllciI6MS40NX0seyJtb250aHMiOjYsIm11bHRpcGxpZXIiOjEuNzV9LHsibW9udGhzIjoxMiwibXVsdGlwbGllciI6Mi4yfSx7Im1vbnRocyI6MjQsIm11bHRpcGxpZXIiOjIuNzV9LHsibW9udGhzIjozNiwibXVsdGlwbGllciI6My4yNX0seyJtb250aHMiOjQ4LCJtdWx0aXBsaWVyIjo0LjI1fV0sImhlYWRNb2RlcmF0b3JUZW51cmUiOlt7Im1vbnRocyI6MCwibXVsdGlwbGllciI6MX0seyJtb250aHMiOjEsIm11bHRpcGxpZXIiOjEuMn0seyJtb250aHMiOjMsIm11bHRpcGxpZXIiOjEuNH0seyJtb250aHMiOjYsIm11bHRpcGxpZXIiOjEuN30seyJtb250aHMiOjEyLCJtdWx0aXBsaWVyIjoxLjh9LHsibW9udGhzIjoyNCwibXVsdGlwbGllciI6M30seyJtb250aHMiOjM2LCJtdWx0aXBsaWVyIjo0LjI1fSx7Im1vbnRocyI6NDgsIm11bHRpcGxpZXIiOjUuNX1dLCJiYWRnZXMiOnsidXNlSGlnaGVzdE9ubHkiOnRydWUsIm11bHRpcGxpZXJzIjp7IlRvcDNDbGlwQ3JlYXRvciI6MS4yNSwiVG9wM0JpdHNEb25hdG9yIjoxLjM1LCJUb3AzU3ViR2lmdGVyIjoxLjQsIkh5cGVUcmFpbkxlYWRlciI6MS41LCJGb3VuZGVyIjoyLjV9fSwidHJhaXRzIjp7Im9uZUFjdGl2ZVRyYWl0Ijp0cnVlLCJuZXdSb2xsUmVwbGFjZXNPbGQiOnRydWUsInJhcml0eUNoYW5jZXNQZXJjZW50Ijp7IkNvbW1vbiI6NTAsIlVuY29tbW9uIjoyNSwiUmFyZSI6MTUsIkVwaWMiOjcsIkxlZ2VuZGFyeSI6MiwiTXl0aGljYWwiOjF9LCJ0cmFpdHNCeVJhcml0eSI6eyJDb21tb24iOlsiUHJpc21hdGljIiwiR29sZGVuIFNvdWwiXSwiVW5jb21tb24iOlsiQ2VsZXN0aWFsIEJsb29kbGluZSIsIkJsZXNzZWQiXSwiUmFyZSI6WyJWb2lkYm9ybiIsIkVsdXNpdmUiXSwiRXBpYyI6WyJVbnN0YWJsZSJdLCJMZWdlbmRhcnkiOlsiTGVnZW5kYXJ5Il0sIk15dGhpY2FsIjpbIkNyaXRpY2FsIl19LCJtdWx0aXBsaWVycyI6eyJQcmlzbWF0aWMiOjEuMjUsIkdvbGRlbiBTb3VsIjoxLjI1LCJWb2lkYm9ybiI6MS41LCJDZWxlc3RpYWwgQmxvb2RsaW5lIjoxLjUsIlVuc3RhYmxlIjoxLjc1LCJFbHVzaXZlIjoyLCJCbGVzc2VkIjoxLjI1LCJMZWdlbmRhcnkiOjEuNzUsIlVub2J0YWluYWJsZSI6MywiQ3JpdGljYWwiOjN9LCJtdXRhdGlvbkJvbnVzZXMiOnsiUHJpc21hdGljIjp7IlJhaW5ib3ciOjIsImFwcGxpZXNUbyI6ImNhdGNoZXIifSwiR29sZGVuIFNvdWwiOnsiR29sZGVuIjozLCJhcHBsaWVzVG8iOiJjYXRjaGVyIn0sIlZvaWRib3JuIjp7IlZvaWQiOjMsImFwcGxpZXNUbyI6ImNhdGNoZXIifSwiQ2VsZXN0aWFsIEJsb29kbGluZSI6eyJDZWxlc3RpYWwiOjIsImFwcGxpZXNUbyI6ImNhdGNoZXIifSwiVW5zdGFibGUiOnsibXVsdGlwbGVNdXRhdGlvbkJvbnVzIjp0cnVlfSwiRWx1c2l2ZSI6e30sIkJsZXNzZWQiOnsicmFyZU11dGF0aW9uQm9udXMiOnRydWV9LCJMZWdlbmRhcnkiOnsiaGlnaGVyVGllck11dGF0aW9uQm9udXMiOnRydWV9LCJDcml0aWNhbCI6eyJhbGxvd3NKdXN0TXV0YXRpb24iOnRydWUsImFwcGxpZXNUbyI6ImNhdGNoZXIifX0sInJvbGxUaWVycyI6W3sibmFtZSI6IkNvbW1vbiIsImNoYW5jZSI6NTAsInRyYWl0cyI6WyJQcmlzbWF0aWMiLCJHb2xkZW4gU291bCJdfSx7Im5hbWUiOiJVbmNvbW1vbiIsImNoYW5jZSI6MjUsInRyYWl0cyI6WyJDZWxlc3RpYWwgQmxvb2RsaW5lIiwiQmxlc3NlZCJdfSx7Im5hbWUiOiJSYXJlIiwiY2hhbmNlIjoxNSwidHJhaXRzIjpbIlZvaWRib3JuIiwiRWx1c2l2ZSJdfSx7Im5hbWUiOiJFcGljIiwiY2hhbmNlIjo3LCJ0cmFpdHMiOlsiVW5zdGFibGUiXX0seyJuYW1lIjoiTGVnZW5kYXJ5IiwiY2hhbmNlIjoyLCJ0cmFpdHMiOlsiTGVnZW5kYXJ5Il19LHsibmFtZSI6Ik15dGhpYyIsImNoYW5jZSI6MSwidHJhaXRzIjpbIkNyaXRpY2FsIl19XX0sImJhc2VSYXJpdGllcyI6W3sibWluaW11bSI6MSwibWF4aW11bSI6MiwibmFtZSI6IkNvbW1vbiJ9LHsibWluaW11bSI6MiwibWF4aW11bSI6NCwibmFtZSI6IlVuY29tbW9uIn0seyJtaW5pbXVtIjo0LCJtYXhpbXVtIjo4LCJuYW1lIjoiUmFyZSJ9LHsibWluaW11bSI6OCwibWF4aW11bSI6MTUsIm5hbWUiOiJFcGljIn0seyJtaW5pbXVtIjoxNSwibWF4aW11bSI6MjUsIm5hbWUiOiJMZWdlbmRhcnkifSx7Im1pbmltdW0iOjI1LCJtYXhpbXVtIjo0MCwibmFtZSI6Ik15dGhpYyJ9LHsibWluaW11bSI6NDAsIm1heGltdW0iOjY1LCJuYW1lIjoiUmFkaWFudCJ9LHsibWluaW11bSI6NjUsIm1heGltdW0iOjEwMCwibmFtZSI6IkNlbGVzdGlhbCJ9LHsibWluaW11bSI6MTAwLCJtYXhpbXVtIjoxNTAsIm5hbWUiOiJEaXZpbmUifSx7Im1pbmltdW0iOjE1MCwibWF4aW11bSI6MjI1LCJuYW1lIjoiVHJhbnNjZW5kZW50In0seyJtaW5pbXVtIjoyMjUsIm1heGltdW0iOjMyNSwibmFtZSI6IkV0ZXJuYWwifSx7Im1pbmltdW0iOjMyNSwibWF4aW11bSI6NDc1LCJuYW1lIjoiSW1tb3J0YWwifSx7Im1pbmltdW0iOjQ3NSwibWF4aW11bSI6NzAwLCJuYW1lIjoiUHJpbW9yZGlhbCJ9LHsibWluaW11bSI6NzAwLCJtYXhpbXVtIjoxMDAwLCJuYW1lIjoiQXNjZW5kYW50In0seyJtaW5pbXVtIjoxMDAwLCJtYXhpbXVtIjoxNDAwLCJuYW1lIjoiQ29zbWljIn0seyJtaW5pbXVtIjoxNDAwLCJtYXhpbXVtIjoxODUwLCJuYW1lIjoiSW5maW5pdGUifSx7Im1pbmltdW0iOjE4NTAsIm1heGltdW0iOjI1MDAsIm5hbWUiOiJBYnNvbHV0ZSJ9LHsibWluaW11bSI6MjUwMCwibWF4aW11bSI6bnVsbCwibmFtZSI6IkFic29sdXRlIn1dLCJtdXRhdGlvbnMiOnsiR29sZGVuIjowLjE1LCJGcm96ZW4iOjAuMDgsIlZvaWQiOjAuMDUsIlJhaW5ib3ciOjAuMDMsIkNlbGVzdGlhbCI6MC4wMTUsIkNvcnJ1cHRlZCI6MC4wMSwiSnVzdF8iOjAuMDAwNX0sImNhdGNoZXJQcm9ncmVzc2lvbiI6W3sibGV2ZWwiOjEsImNhdGNoZXMiOjAsIm11dGF0aW9uTHVjayI6MH0seyJsZXZlbCI6MiwiY2F0Y2hlcyI6NSwibXV0YXRpb25MdWNrIjowLjAyfSx7ImxldmVsIjozLCJjYXRjaGVzIjoxMCwibXV0YXRpb25MdWNrIjowLjA0fSx7ImxldmVsIjo0LCJjYXRjaGVzIjoxNSwibXV0YXRpb25MdWNrIjowLjA2fSx7ImxldmVsIjo1LCJjYXRjaGVzIjoyMCwibXV0YXRpb25MdWNrIjowLjA5fSx7ImxldmVsIjo2LCJjYXRjaGVzIjozMCwibXV0YXRpb25MdWNrIjowLjEyfSx7ImxldmVsIjo3LCJjYXRjaGVzIjo0MCwibXV0YXRpb25MdWNrIjowLjE2fSx7ImxldmVsIjo4LCJjYXRjaGVzIjo1MCwibXV0YXRpb25MdWNrIjowLjJ9LHsibGV2ZWwiOjksImNhdGNoZXMiOjYwLCJtdXRhdGlvbkx1Y2siOjAuMjV9LHsibGV2ZWwiOjEwLCJjYXRjaGVzIjo3NSwibXV0YXRpb25MdWNrIjowLjN9LHsibGV2ZWwiOjExLCJjYXRjaGVzIjo4MCwibXV0YXRpb25MdWNrIjowLjMxfV0sInNjb3JpbmciOnsicG9pbnRzUGVyQ29sbGVjdGlibGUiOiJjb21iaW5lZE9kZHNEZW5vbWluYXRvciIsImxlYWRlcmJvYXJkUGxhY2VzIjozLCJpbmNsdWRlRHVwbGljYXRlQ29sbGVjdGlibGVzIjpmYWxzZSwiZGlzcGxheUZvcm1hdCI6IjEve3RvdGFsUG9pbnRzfSIsIm11dGF0aW9uT2Rkc1VzZUJhc2VDaGFuY2VzIjp0cnVlfSwiY29tbWFuZHMiOnsiY2F0Y2giOiIhY2F0Y2giLCJjYXRjaFN0YXRzIjoiIWNhdGNoc3RhdHMiLCJjb2xsZWN0aW9uIjoiIWNvbGxlY3Rpb24iLCJ0b3BDYXRjaGVycyI6IiF0b3BjYXRjaGVycyIsInRyYWl0IjoiIXRyYWl0In0sImFkbWluIjp7ImhlYWRNb2RlcmF0b3JzSGF2ZUJyb2FkY2FzdGVyUGVybWlzc2lvbnMiOnRydWUsInZlcmlmeVBlcm1pc3Npb25zVXNpbmdUd2l0Y2hSb2xlIjp0cnVlLCJsb2dBZG1pbkFjdGlvbnMiOnRydWV9LCJjYXRjaENvbW1hbmQiOnsiY2F0Y2hlclRyYWl0TXV0YXRpb25NdWx0aXBsaWVycyI6eyJDcml0aWNhbCI6eyJKdXN0XyI6MTAwfSwiR29sZGVuIFNvdWwiOnsiR29sZGVuIjozfSwiUHJpc21hdGljIjp7IlJhaW5ib3ciOjJ9LCJWb2lkYm9ybiI6eyJWb2lkIjozfSwiQ2VsZXN0aWFsIEJsb29kbGluZSI6eyJDZWxlc3RpYWwiOjJ9fSwibXV0YXRpb25DaGFuY2VQZXJjZW50Ijp7IkdvbGRlbiI6MTUsIkZyb3plbiI6OCwiVm9pZCI6NSwiUmFpbmJvdyI6MywiQ2VsZXN0aWFsIjoxLjUsIkNvcnJ1cHRlZCI6MSwiSnVzdF8iOjAuMDV9LCJ0cmFpdE11dGF0aW9uTXVsdGlwbGllcnMiOnt9LCJhbm5vdW5jZUZhaWxlZENhdGNoZXMiOmZhbHNlLCJub3RlcyI6Ik11dGF0aW9uIGNoYW5jZXMgYXJlIHBlcmNlbnRhZ2VzLiBQcmlzbWF0aWMvUmFpbmJvdyB4MiwgR29sZGVuIFNvdWwvR29sZGVuIHgzLCBWb2lkYm9ybi9Wb2lkIHgzLCBhbmQgQ2VsZXN0aWFsIEJsb29kbGluZS9DZWxlc3RpYWwgeDIgYXJlIENBVENIRVItc2lkZTogdGhlIHBlcnNvbiBob2xkaW5nIHRoZSB0cmFpdCByZWNlaXZlcyB0aGUgYm9udXMgd2hlbiB0aGV5IGNhdGNoIHNvbWVvbmUgZWxzZS4gQ3JpdGljYWwgaXMgYWxzbyBjYXRjaGVyLXNpZGUgYW5kIHNldHMgSnVzdF8gdG8gZXhhY3RseSA1JSAoMTAweCBpdHMgMC4wNSUgYmFzZSBjaGFuY2UpOyBubyBvdGhlciBjYXRjaGVyIGNhbiByb2xsIEp1c3RfLiBKdXN0XyBpcyBleGVtcHQgZnJvbSBtdXRhdGlvbi1sZXZlbCBsdWNrIGluY3JlYXNlcy4gTXV0YXRpb24gcm9sbHMgYXJlIGluZGVwZW5kZW50IGFuZCBjYW4gc3RhY2suIiwiZGVsZXRlQ2F0Y2hDb21tYW5kTWVzc2FnZXMiOmZhbHNlfSwibWFuYWdlbWVudENvbW1hbmRzIjp7ImhlYWRNb2RzRW5hYmxlZCI6dHJ1ZX19";

    private static readonly string[] CommandIds = new string[]
    {
        "45bc67d8-0eef-4a21-a2ff-3c9ab891743c", // !catch
        "798c93f5-df14-4107-925b-a823c39b5b7e", // !catchstats
        "0babc70e-fac3-4cf6-9dab-39f983ad71a3", // !collection
        "ae52d4ab-1654-4e36-a95e-64eae670d746", // !topcatchers
        "cd18cb38-f421-4c1e-8fc1-45e9d076f9c2", // !trait
        "0e808201-8bd9-4b94-873d-287aab934752", // !cgaddcatches
        "f8d45743-36d8-4ab4-b405-ec4fdb25df4f", // !cgsetcatches
        "616b4e91-771d-409f-9cc6-33dfc04a0870", // !cgsetwatchtime
        "e7dc7a35-035d-493d-adbe-2db6a4813297", // !cgresetprogress
        "4873ab2b-bdd5-4cdd-9ee9-5006954b5911", // !cgtrait
        "089ae8b0-bbc6-45aa-994c-7a37686eb420", // !cgcleartrait
        "a605f50a-2880-44b6-a2c0-e181ae496674", // !cgresettraitcooldown
        "a67d9f5b-a04e-46d6-8362-2895884aa444", // !cggrant
        "06da2627-703e-4f17-9852-369f16d559fc", // !cgremove
        "23708130-366e-45b2-94a8-090ec89dbeb9", // !cgclearcollection
        "6e78fca8-a36a-4f98-8a72-49880a8682c4", // !cghelp
        "128fafe0-471a-45df-ac11-a74ca8950520", // !cgprofile
        "30862f09-c1c4-4c65-8be6-fe9a853cc460", // !traits
        "b39d7092-1d99-4247-a883-30e6d3b807c2", // !mutations
        "a89b8322-02ab-4381-8fc9-2e24766c3049", // !cgsetmodtime
        "2ee87446-83da-4c56-bdcf-781158d0272a", // !cgsetheadmodtime
        "7ce062a3-9b92-4901-9d1e-eb7f021cc937", // !cgclearallcollections
        "c1666726-9a1e-41c4-a173-5976eb693d19", // !cgsetcatchpercent
        "46dd7b4a-c9e4-483e-8670-5774ae054990", // !cgrecalculate
        "82f91e50-3967-45ee-befe-d2e466b74a32", // !cgtenureaudit
        "b7d0c4d3-6a1a-4b9e-bf0a-9a6e6c6f2d3e"  // !cgsilent
    };

    private static readonly string[] TimerNames = new string[]
    {
        "CatchGame - Follow Check",
        "CatchGame - Sub Check",
        "CatchGame - Twitch Role Check"
    };

    public bool Execute()
    {
        try
        {
            string documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            string dataFolder = Path.Combine(documents, "TwitchCatchGame", "Data");
            Directory.CreateDirectory(dataFolder);

            string configPath = Path.Combine(dataFolder, "config.json");
            JObject defaults = JObject.Parse(Encoding.UTF8.GetString(Convert.FromBase64String(DefaultConfigBase64)));
            bool configChanged = false;
            JObject config;

            if (!File.Exists(configPath))
            {
                config = (JObject)defaults.DeepClone();
                File.WriteAllText(configPath, config.ToString(Newtonsoft.Json.Formatting.Indented), new UTF8Encoding(false));
                CPH.LogInfo("TwitchCatchGame setup: Created full default config.json.");
            }
            else
            {
                config = JObject.Parse(File.ReadAllText(configPath));
                configChanged = MigrateMutationBonusesToCatcher(config);
                configChanged |= MergeMissing(config, defaults);
                configChanged |= MigrateMutationBonusesToCatcher(config);
                configChanged |= MigrateFinalizedRules(config, defaults);

                // Required tables cannot be empty: restore only empty required tables from defaults.
                configChanged |= RestoreEmptyArray(config, defaults, "followAge");
                configChanged |= RestoreEmptyArray(config, defaults, "moderatorTenure");
                configChanged |= RestoreEmptyArray(config, defaults, "headModeratorTenure");
                configChanged |= RestoreEmptyArray(config, defaults, "baseRarities");
                configChanged |= RestoreEmptyArray(config, defaults, "catcherProgression");
                configChanged |= RestoreEmptyArray(config, defaults, "watchtime", "milestones");
                configChanged |= RestoreEmptyArray(config, defaults, "traits", "rollTiers");
                configChanged |= RestoreEmptyArray(config, defaults, "subscriptionTenure", "tiers", "Tier1");
                configChanged |= RestoreEmptyArray(config, defaults, "subscriptionTenure", "tiers", "Tier2");
                configChanged |= RestoreEmptyArray(config, defaults, "subscriptionTenure", "tiers", "Tier3");

                if (configChanged)
                {
                    File.Copy(configPath, configPath + ".bak", true);
                    File.WriteAllText(configPath, config.ToString(Newtonsoft.Json.Formatting.Indented), new UTF8Encoding(false));
                    CPH.LogInfo("TwitchCatchGame setup: Added missing default config values. Previous config backed up to config.json.bak.");
                }
                else
                {
                    CPH.LogInfo("TwitchCatchGame setup: Existing config.json already contains the required defaults.");
                }
            }

            string configProblem;
            if (!ValidateConfig(config, out configProblem))
            {
                CPH.LogError("TwitchCatchGame setup stopped before enabling commands: config validation failed: " + configProblem);
                return false;
            }

            string playersPath = Path.Combine(dataFolder, "players.json");
            if (!File.Exists(playersPath))
            {
                JObject initialData = new JObject();
                initialData["players"] = new JObject();
                File.WriteAllText(playersPath, initialData.ToString(Newtonsoft.Json.Formatting.Indented), new UTF8Encoding(false));
                CPH.LogInfo("TwitchCatchGame setup: Created players.json.");
            }
            else
            {
                JObject existingRoot = JObject.Parse(File.ReadAllText(playersPath));
                JObject players = existingRoot["players"] as JObject;
                if (players == null)
                {
                    CPH.LogError("TwitchCatchGame setup stopped: existing players.json does not contain a valid 'players' object. No player data was overwritten.");
                    return false;
                }

                int normalized = 0;
                DateTimeOffset now = DateTimeOffset.UtcNow;
                foreach (JProperty entry in players.Properties())
                {
                    JObject player = entry.Value as JObject;
                    if (player == null) continue;
                    bool changed = false;
                    changed |= SetDefault(player, "twitchUserId", entry.Name);
                    changed |= SetDefault(player, "username", entry.Name);
                    changed |= SetDefault(player, "displayName", (string)player["username"] ?? entry.Name);
                    changed |= SetDefault(player, "firstSeenUtc", now.ToString("o"));
                    changed |= SetDefault(player, "watchtimeSeconds", 0);
                    changed |= SetDefault(player, "followSeconds", 0);
                    changed |= SetDefault(player, "isFollowing", false);
                    changed |= SetDefault(player, "followStartedUtc", JValue.CreateNull());
                    changed |= SetDefault(player, "followHistoryInitialized", false);
                    changed |= SetDefault(player, "isVip", false);
                    changed |= SetDefault(player, "isBroadcaster", false);
                    changed |= SetDefault(player, "activeTrait", JValue.CreateNull());
                    changed |= SetDefault(player, "successfulCatches", 0);
                    if (!(player["badges"] is JArray)) { player["badges"] = new JArray(); changed = true; }
                    if (!(player["collection"] is JArray)) { player["collection"] = new JArray(); changed = true; }

                    JObject sub = player["subscription"] as JObject;
                    if (sub == null) { sub = new JObject(); player["subscription"] = sub; changed = true; }
                    changed |= SetDefault(sub, "currentTier", 0);
                    changed |= SetDefault(sub, "lifetimeSeconds", 0);
                    changed |= SetDefault(sub, "isSubscribed", false);
                    if (sub.Property("tierSeconds") != null) { sub.Remove("tierSeconds"); changed = true; }
                    if (sub.Property("currentTierStartedUtc") != null) { sub.Remove("currentTierStartedUtc"); changed = true; }

                    JObject mod = player["moderator"] as JObject;
                    if (mod == null) { mod = new JObject(); player["moderator"] = mod; changed = true; }
                    changed |= SetDefault(mod, "isModerator", false);
                    changed |= SetDefault(mod, "moderatorSeconds", 0);
                    changed |= SetDefault(mod, "moderatorStartedUtc", JValue.CreateNull());
                    changed |= SetDefault(mod, "moderatorLastUpdatedUtc", JValue.CreateNull());
                    changed |= SetDefault(mod, "isHeadModerator", false);
                    changed |= SetDefault(mod, "headModeratorSeconds", 0);
                    changed |= SetDefault(mod, "headModeratorStartedUtc", JValue.CreateNull());
                    changed |= SetDefault(mod, "headModeratorLastUpdatedUtc", JValue.CreateNull());
                    if (changed) normalized++;
                }

                if (normalized > 0)
                {
                    File.Copy(playersPath, playersPath + ".bak", true);
                    File.WriteAllText(playersPath, existingRoot.ToString(Newtonsoft.Json.Formatting.Indented), new UTF8Encoding(false));
                }
                CPH.LogInfo("TwitchCatchGame setup: Existing players.json is valid. Records normalized: " + normalized);
            }

            // The custom group is created empty. The broadcaster is always authorized separately.
            if (!CPH.GroupExists(HeadModeratorGroup))
            {
                if (!CPH.AddGroup(HeadModeratorGroup) && !CPH.GroupExists(HeadModeratorGroup))
                {
                    CPH.LogError("TwitchCatchGame setup stopped: could not create the Head Moderator group.");
                    return false;
                }
                CPH.LogInfo("TwitchCatchGame setup: Created empty group '" + HeadModeratorGroup + "'. Add trusted Head Mods to this group when needed.");
            }

            // Run one initial role synchronization before enabling chat commands.
            // It executes inline on this action's blocking Player Data queue.
            // If the Twitch broadcaster account is not authenticated yet, installation
            // still completes and the enabled 15-minute Role Check retries later.
            try
            {
                bool initialRoleSyncInvoked = CPH.RunAction("CatchGame - Sync Twitch Roles", true);
                if (initialRoleSyncInvoked)
                {
                    CPH.LogInfo("TwitchCatchGame setup: Initial Twitch role synchronization was invoked.");
                }
                else
                {
                    CPH.LogInfo("TwitchCatchGame setup: Initial role synchronization did not complete. The enabled 15-minute Twitch Role Check will retry; confirm the broadcaster account is connected if needed.");
                }
            }
            catch (Exception roleSyncEx)
            {
                CPH.LogInfo("TwitchCatchGame setup: Initial role synchronization could not run: " + roleSyncEx.Message + ". The enabled 15-minute Twitch Role Check will retry.");
            }

            int commandsEnabled = 0;
            foreach (string commandId in CommandIds)
            {
                try
                {
                    CPH.EnableCommand(commandId);
                    commandsEnabled++;
                }
                catch (Exception commandEx)
                {
                    CPH.LogError("TwitchCatchGame setup: Could not enable imported command " + commandId + ": " + commandEx.Message);
                }
            }

            int timersEnabled = 0;
            foreach (string timerName in TimerNames)
            {
                try
                {
                    CPH.EnableTimer(timerName);
                    timersEnabled++;
                }
                catch (Exception timerEx)
                {
                    CPH.LogError("TwitchCatchGame setup: Could not enable timer '" + timerName + "': " + timerEx.Message);
                }
            }

            if (commandsEnabled != CommandIds.Length || timersEnabled != TimerNames.Length)
            {
                CPH.LogError("TwitchCatchGame setup incomplete. Commands enabled: " + commandsEnabled + "/" + CommandIds.Length +"; timers enabled: " + timersEnabled + "/" + TimerNames.Length + ". Check the import preview and Streamer.bot log.");
                return false;
            }

            CPH.LogInfo("TwitchCatchGame setup completed successfully. Full config valid; player data ready; Head Moderator group ready; initial role sync attempted; commands enabled: " + commandsEnabled + "; timers enabled: " + timersEnabled + " (Follow, Sub, Twitch Role Check). Historical StreamElements import remains disabled by default.");
            return true;
        }
        catch (Exception ex)
        {
            CPH.LogError("TwitchCatchGame setup failed: " + ex.GetType().Name + " - " + ex.Message);
            return false;
        }
    }

    private bool MergeMissing(JObject target, JObject defaults)
    {
        bool changed = false;
        foreach (JProperty property in defaults.Properties())
        {
            JToken current = target[property.Name];
            if (current == null || current.Type == JTokenType.Null)
            {
                target[property.Name] = property.Value.DeepClone();
                changed = true;
                continue;
            }

            JObject currentObject = current as JObject;
            JObject defaultObject = property.Value as JObject;
            if (currentObject != null && defaultObject != null)
                changed |= MergeMissing(currentObject, defaultObject);
        }
        return changed;
    }

    private bool RestoreEmptyArray(JObject target, JObject defaults, params string[] path)
    {
        JToken current = GetPath(target, path);
        JToken fallback = GetPath(defaults, path);
        JArray currentArray = current as JArray;
        JArray fallbackArray = fallback as JArray;
        if (currentArray != null && currentArray.Count == 0 && fallbackArray != null && fallbackArray.Count > 0)
        {
            SetPath(target, path, fallbackArray.DeepClone());
            return true;
        }
        return false;
    }

    private JToken GetPath(JObject root, string[] path)
    {
        JToken current = root;
        foreach (string part in path)
        {
            JObject obj = current as JObject;
            if (obj == null) return null;
            current = obj[part];
            if (current == null) return null;
        }
        return current;
    }

    private void SetPath(JObject root, string[] path, JToken value)
    {
        JObject current = root;
        for (int i = 0; i < path.Length - 1; i++)
        {
            JObject next = current[path[i]] as JObject;
            if (next == null) return;
            current = next;
        }
        current[path[path.Length - 1]] = value;
    }

    private bool MigrateFinalizedRules(JObject config, JObject defaults)
    {
        if (config == null) return false;
        bool changed = false;

        // The final rank multipliers supersede the previous 1.1.8 defaults.
        JObject catchSettings = config["catch"] as JObject;
        JObject ranks = catchSettings == null ? null : catchSettings["difficultyMultipliers"] as JObject;
        if (ranks != null)
        {
            changed |= ReplaceLegacyNumber(ranks, "VIP", 1.75, 1.35);
            changed |= ReplaceLegacyNumber(ranks, "Tier1Subscriber", 2.25, 1.75);
            changed |= ReplaceLegacyNumber(ranks, "Tier2Subscriber", 2.75, 2.10);
            changed |= ReplaceLegacyNumber(ranks, "Tier3Subscriber", 3.25, 2.50);
        }

        // Critical is the finalized trait name. Convert old Unobtainable labels
        // without changing any other trait or progression data.
        JObject traits = config["traits"] as JObject;
        JObject byRarity = traits == null ? null : traits["traitsByRarity"] as JObject;
        JArray mythical = byRarity == null ? null : byRarity["Mythical"] as JArray;
        if (mythical != null && mythical.Count == 1 &&
            string.Equals((string)mythical[0], "Unobtainable", StringComparison.OrdinalIgnoreCase))
        {
            mythical[0] = "Critical";
            changed = true;
        }

        JObject defaultTraits = defaults == null ? null : defaults["traits"] as JObject;
        JArray currentRollTiers = traits == null ? null : traits["rollTiers"] as JArray;
        if (IsLegacyTraitRollTable(currentRollTiers) && defaultTraits != null && defaultTraits["rollTiers"] is JArray)
        {
            traits["rollTiers"] = defaultTraits["rollTiers"].DeepClone();
            changed = true;
        }

        JObject currentByRarity = traits == null ? null : traits["traitsByRarity"] as JObject;
        if (IsLegacyTraitsByRarity(currentByRarity) && defaultTraits != null && defaultTraits["traitsByRarity"] is JObject)
        {
            traits["traitsByRarity"] = defaultTraits["traitsByRarity"].DeepClone();
            changed = true;
        }

        JObject mutationBonuses = traits == null ? null : traits["mutationBonuses"] as JObject;
        if (mutationBonuses != null && mutationBonuses["Unobtainable"] != null)
        {
            JObject oldBonus = mutationBonuses["Unobtainable"] as JObject;
            JObject criticalBonus = mutationBonuses["Critical"] as JObject;
            if (criticalBonus == null)
            {
                criticalBonus = oldBonus == null ? new JObject() : (JObject)oldBonus.DeepClone();
                mutationBonuses["Critical"] = criticalBonus;
            }
            if (criticalBonus["allowsJustMutation"] == null) criticalBonus["allowsJustMutation"] = true;
            if (criticalBonus["appliesTo"] == null) criticalBonus["appliesTo"] = "catcher";
            mutationBonuses.Remove("Unobtainable");
            changed = true;
        }

        // The top-level mutation table stores probabilities as fractions.
        // 0.05 was the old, incorrect 5% value; 0.0005 is the finalized 0.05%.
        JObject mutations = config["mutations"] as JObject;
        if (mutations != null)
            changed |= ReplaceLegacyNumber(mutations, "Just_", 0.05, 0.0005);

        return changed;
    }

    private bool IsLegacyTraitRollTable(JArray rows)
    {
        if (rows == null || rows.Count != 6) return false;
        string[] names = new string[] { "Common", "Uncommon", "Rare", "Epic", "Legendary", "Mythic" };
        double[] chances = new double[] { 50.0, 25.0, 15.0, 7.0, 2.0, 1.0 };
        string[][] traits = new string[][]
        {
            new string[] { "Prismatic", "Blessed" },
            new string[] { "Golden Soul" },
            new string[] { "Voidborn", "Celestial Bloodline" },
            new string[] { "Unstable", "Legendary" },
            new string[] { "Elusive" },
            new string[] { "Critical" }
        };
        for (int i = 0; i < rows.Count; i++)
        {
            JObject row = rows[i] as JObject;
            JArray rowTraits = row == null ? null : row["traits"] as JArray;
            if (row == null || rowTraits == null ||
                !string.Equals((string)row["name"], names[i], StringComparison.OrdinalIgnoreCase) ||
                Math.Abs(ReadNumber(row["chance"]) - chances[i]) > 0.000001 ||
                rowTraits.Count != traits[i].Length) return false;
            for (int j = 0; j < rowTraits.Count; j++)
                if (!string.Equals((string)rowTraits[j], traits[i][j], StringComparison.OrdinalIgnoreCase))
                    return false;
        }
        return true;
    }

    private bool IsLegacyTraitsByRarity(JObject byRarity)
    {
        if (byRarity == null) return false;
        return HasTraitInTier(byRarity, "Common", "Blessed") &&
            HasTraitInTier(byRarity, "Uncommon", "Golden Soul") &&
            HasTraitInTier(byRarity, "Rare", "Celestial Bloodline") &&
            HasTraitInTier(byRarity, "Epic", "Legendary") &&
            HasTraitInTier(byRarity, "Legendary", "Elusive");
    }

    private bool HasTraitInTier(JObject byRarity, string tier, string trait)
    {
        JArray values = byRarity[tier] as JArray;
        if (values == null) return false;
        foreach (JToken value in values)
            if (string.Equals((string)value, trait, StringComparison.OrdinalIgnoreCase)) return true;
        return false;
    }

    private bool ReplaceLegacyNumber(JObject obj, string key, double oldValue, double newValue)
    {
        if (obj == null || obj[key] == null) return false;
        double current;
        if (!double.TryParse(obj[key].ToString(), NumberStyles.Any, CultureInfo.InvariantCulture, out current))
            return false;
        if (Math.Abs(current - oldValue) > 0.0000001) return false;
        obj[key] = newValue;
        return true;
    }

    private bool MigrateMutationBonusesToCatcher(JObject config)
    {
        if (config == null) return false;
        JObject catchCommand = config["catchCommand"] as JObject;
        if (catchCommand == null) return false;

        bool changed = false;
        JObject target = catchCommand["traitMutationMultipliers"] as JObject;
        if (target == null)
        {
            target = new JObject();
            catchCommand["traitMutationMultipliers"] = target;
            changed = true;
        }
        JObject catcher = catchCommand["catcherTraitMutationMultipliers"] as JObject;
        if (catcher == null)
        {
            catcher = new JObject();
            catchCommand["catcherTraitMutationMultipliers"] = catcher;
            changed = true;
        }

        string[] names = new string[] { "Prismatic", "Golden Soul", "Voidborn", "Celestial Bloodline" };
        string[] mutations = new string[] { "Rainbow", "Golden", "Void", "Celestial" };
        double[] defaults = new double[] { 2.0, 3.0, 3.0, 2.0 };
        for (int i = 0; i < names.Length; i++)
        {
            JObject oldTrait = target[names[i]] as JObject;
            JObject newTrait = catcher[names[i]] as JObject;
            if (newTrait == null)
            {
                newTrait = new JObject();
                catcher[names[i]] = newTrait;
                changed = true;
            }
            if (oldTrait != null)
            {
                foreach (JProperty legacyProperty in oldTrait.Properties())
                {
                    if (newTrait[legacyProperty.Name] == null)
                    {
                        newTrait[legacyProperty.Name] = legacyProperty.Value.DeepClone();
                        changed = true;
                    }
                }
            }
            string mutation = mutations[i];
            if (newTrait[mutation] == null)
            {
                newTrait[mutation] = defaults[i];
                changed = true;
            }
            if (target[names[i]] != null)
            {
                target.Remove(names[i]);
                changed = true;
            }
        }

        JObject oldCritical = target["Critical"] as JObject;
        JObject oldUntouchable = target["Untouchable"] as JObject;
        JObject oldUnobtainable = target["Unobtainable"] as JObject;
        if (oldCritical == null || oldCritical["Just_"] == null)
            oldCritical = oldUntouchable != null && oldUntouchable["Just_"] != null ? oldUntouchable : oldUnobtainable;
        JObject critical = catcher["Critical"] as JObject;
        if (critical == null)
        {
            critical = new JObject();
            catcher["Critical"] = critical;
            changed = true;
        }
        if (critical["Just_"] == null && oldCritical != null && oldCritical["Just_"] != null)
        {
            critical["Just_"] = oldCritical["Just_"].DeepClone();
            changed = true;
        }
        if (critical["Just_"] == null)
        {
            critical["Just_"] = 100.0;
            changed = true;
        }
        if (target["Critical"] != null) { target.Remove("Critical"); changed = true; }
        if (target["Untouchable"] != null) { target.Remove("Untouchable"); changed = true; }
        if (target["Unobtainable"] != null) { target.Remove("Unobtainable"); changed = true; }

        JObject traits = config["traits"] as JObject;
        JObject metadata = traits == null ? null : traits["mutationBonuses"] as JObject;
        if (metadata != null)
        {
            foreach (string name in names)
            {
                JObject entry = metadata[name] as JObject;
                if (entry != null && !string.Equals((string)entry["appliesTo"], "catcher", StringComparison.OrdinalIgnoreCase))
                {
                    entry["appliesTo"] = "catcher";
                    changed = true;
                }
            }
            JObject unobtainable = metadata["Unobtainable"] as JObject;
            if (unobtainable != null && !string.Equals((string)unobtainable["appliesTo"], "catcher", StringComparison.OrdinalIgnoreCase))
            {
                unobtainable["appliesTo"] = "catcher";
                changed = true;
            }
        }

        string notes = "Mutation chances are percentages. Prismatic/Rainbow x2, Golden Soul/Golden x3, Voidborn/Void x3, and Celestial Bloodline/Celestial x2 are CATCHER-side: the person holding the trait receives the bonus when they catch someone else. Critical is also catcher-side and sets Just_ to exactly 5% (100x its 0.05% base chance); no other catcher can roll Just_. Just_ is exempt from mutation-level luck increases. Mutation rolls are independent and can stack.";
        if (!string.Equals((string)catchCommand["notes"], notes, StringComparison.Ordinal))
        {
            catchCommand["notes"] = notes;
            changed = true;
        }
        return changed;
    }

    private bool ValidateConfig(JObject c, out string problem)
    {
        problem = "";
        JObject catchConfig = c["catch"] as JObject;
        JObject ranks = catchConfig == null ? null : catchConfig["difficultyMultipliers"] as JObject;
        if (catchConfig == null || !IsNumber(catchConfig["baseChancePercent"]) ||
            !IsNumber(catchConfig["difficultyCoefficient"]) || ranks == null ||
            ReadNumber(catchConfig["baseChancePercent"]) <= 0.0 ||
            ReadNumber(catchConfig["baseChancePercent"]) > 100.0 ||
            ReadNumber(catchConfig["difficultyCoefficient"]) <= 0.0)
        { problem = "catch settings or catch.difficultyMultipliers are missing/invalid"; return false; }

        string[] rankKeys = new string[] { "Follower", "VIP", "Tier1Subscriber", "Tier2Subscriber", "Tier3Subscriber", "Moderator", "HeadModerator", "Broadcaster" };
        foreach (string key in rankKeys)
        {
            if (!IsNumber(ranks[key]) || ReadNumber(ranks[key]) <= 0.0)
            { problem = "catch.difficultyMultipliers." + key + " is missing or invalid"; return false; }
        }

        JObject watch = c["watchtime"] as JObject;
        if (watch == null || !IsNumber(watch["scale"]) || !IsNumber(watch["divisor"]) ||
            ReadNumber(watch["scale"]) <= 0.0 || ReadNumber(watch["divisor"]) <= 0.0 ||
            !ValidateThresholdTable(watch["milestones"], "hours"))
        { problem = "watchtime settings or milestones are missing/invalid"; return false; }
        JObject historical = watch["historicalImport"] as JObject;
        if (historical == null || historical["enabled"] == null || historical["enabled"].Type != JTokenType.Boolean ||
            historical["dryRun"] == null || historical["dryRun"].Type != JTokenType.Boolean ||
            !IsNumber(historical["maxHoursPerViewer"]) || ReadNumber(historical["maxHoursPerViewer"]) <= 0.0)
        { problem = "watchtime.historicalImport settings are missing/invalid"; return false; }

        if (!ValidateThresholdTable(c["followAge"], "months") ||
            !ValidateThresholdTable(c["moderatorTenure"], "months") ||
            !ValidateThresholdTable(c["headModeratorTenure"], "months"))
        { problem = "one or more required follow/moderator tenure tables are missing or invalid"; return false; }

        JObject subscription = c["subscriptionTenure"] as JObject;
        JObject tiers = subscription == null ? null : subscription["tiers"] as JObject;
        if (tiers == null || !ValidateThresholdTable(tiers["Tier1"], "months") ||
            !ValidateThresholdTable(tiers["Tier2"], "months") || !ValidateThresholdTable(tiers["Tier3"], "months"))
        { problem = "subscriptionTenure.tiers Tier1/Tier2/Tier3 tables are missing or invalid"; return false; }

        JObject badges = c["badges"] as JObject;
        JObject badgeMultipliers = badges == null ? null : badges["multipliers"] as JObject;
        if (badges == null || badges["useHighestOnly"] == null || badges["useHighestOnly"].Type != JTokenType.Boolean || badgeMultipliers == null)
        { problem = "badges configuration is missing/invalid"; return false; }
        string[] badgeKeys = new string[] { "Top3ClipCreator", "Top3BitsDonator", "Top3SubGifter", "HypeTrainLeader", "Founder" };
        foreach (string key in badgeKeys)
        {
            if (!IsNumber(badgeMultipliers[key]) || ReadNumber(badgeMultipliers[key]) <= 0.0)
            { problem = "badges.multipliers." + key + " is missing or invalid"; return false; }
        }

        JObject traits = c["traits"] as JObject;
        JObject traitMultipliers = traits == null ? null : traits["multipliers"] as JObject;
        JArray rollTiers = traits == null ? null : traits["rollTiers"] as JArray;
        if (traits == null || traitMultipliers == null || rollTiers == null || rollTiers.Count == 0)
        { problem = "traits multipliers or rollTiers are missing/invalid"; return false; }
        foreach (JProperty traitProperty in traitMultipliers.Properties())
        {
            if (!IsNumber(traitProperty.Value) || ReadNumber(traitProperty.Value) <= 0.0)
            { problem = "traits.multipliers." + traitProperty.Name + " is invalid"; return false; }
        }
        double rollTotal = 0.0;
        foreach (JToken tierToken in rollTiers)
        {
            JObject tier = tierToken as JObject;
            if (tier == null || !IsNumber(tier["chance"]) || ReadNumber(tier["chance"]) < 0.0 ||
                !(tier["traits"] is JArray) || ((JArray)tier["traits"]).Count == 0)
            { problem = "traits.rollTiers contains an invalid tier"; return false; }
            rollTotal += ReadNumber(tier["chance"]);
            foreach (JToken traitName in (JArray)tier["traits"])
            {
                string name = traitName.Type == JTokenType.String ? (string)traitName : "";
                if (string.IsNullOrWhiteSpace(name) || traitMultipliers[name] == null)
                { problem = "traits.rollTiers references a trait without a configured multiplier"; return false; }
            }
        }
        if (Math.Abs(rollTotal - 100.0) > 0.0001)
        { problem = "traits.rollTiers chances must total 100"; return false; }

        if (!ValidateRarities(c["baseRarities"]))
        { problem = "baseRarities table is missing or invalid"; return false; }
        if (!ValidateProgression(c["catcherProgression"]))
        { problem = "catcherProgression table is missing or invalid"; return false; }

        JObject catchCommand = c["catchCommand"] as JObject;
        JObject mutationChances = catchCommand == null ? null : catchCommand["mutationChancePercent"] as JObject;
        JObject catcherMutation = catchCommand == null ? null : catchCommand["catcherTraitMutationMultipliers"] as JObject;
        if (catchCommand == null || mutationChances == null || catcherMutation == null)
        { problem = "catchCommand mutation settings are missing/invalid"; return false; }
        string[] mutationKeys = new string[] { "Golden", "Frozen", "Void", "Rainbow", "Celestial", "Corrupted", "Just_" };
        foreach (string key in mutationKeys)
        {
            if (!IsNumber(mutationChances[key]) || ReadNumber(mutationChances[key]) < 0.0 || ReadNumber(mutationChances[key]) > 100.0)
            { problem = "catchCommand.mutationChancePercent." + key + " is missing or invalid"; return false; }
        }
        string[] mutationTraits = new string[] { "Prismatic", "Golden Soul", "Voidborn", "Celestial Bloodline", "Critical" };
        string[] mutationNames = new string[] { "Rainbow", "Golden", "Void", "Celestial", "Just_" };
        for (int i = 0; i < mutationTraits.Length; i++)
        {
            JObject traitEntry = catcherMutation[mutationTraits[i]] as JObject;
            if (traitEntry == null || !IsNumber(traitEntry[mutationNames[i]]) || ReadNumber(traitEntry[mutationNames[i]]) <= 0.0)
            { problem = "catchCommand.catcherTraitMutationMultipliers." + mutationTraits[i] + "." + mutationNames[i] + " is missing or invalid"; return false; }
        }

        JObject management = c["managementCommands"] as JObject;
        if (management == null || management["headModsEnabled"] == null || management["headModsEnabled"].Type != JTokenType.Boolean)
        { problem = "managementCommands.headModsEnabled is missing or invalid"; return false; }
        return true;
    }

    private bool ValidateThresholdTable(JToken token, string thresholdKey)
    {
        JArray rows = token as JArray;
        if (rows == null || rows.Count == 0) return false;
        double previous = -1.0;
        foreach (JToken rowToken in rows)
        {
            JObject row = rowToken as JObject;
            if (row == null || !IsNumber(row[thresholdKey]) || !IsNumber(row["multiplier"])) return false;
            double threshold = ReadNumber(row[thresholdKey]);
            double multiplier = ReadNumber(row["multiplier"]);
            if (threshold < 0.0 || threshold < previous || multiplier <= 0.0) return false;
            previous = threshold;
        }
        return true;
    }

    private bool ValidateRarities(JToken token)
    {
        JArray rows = token as JArray;
        if (rows == null || rows.Count == 0) return false;
        double previousMinimum = -1.0;
        foreach (JToken rowToken in rows)
        {
            JObject row = rowToken as JObject;
            if (row == null || !IsNumber(row["minimum"]) || row["name"] == null || row["name"].Type != JTokenType.String)
                return false;
            double minimum = ReadNumber(row["minimum"]);
            if (minimum < 0.0 || minimum < previousMinimum) return false;
            if (row["maximum"] != null && row["maximum"].Type != JTokenType.Null && !IsNumber(row["maximum"])) return false;
            if (row["maximum"] != null && row["maximum"].Type != JTokenType.Null && ReadNumber(row["maximum"]) < minimum) return false;
            previousMinimum = minimum;
        }
        return true;
    }

    private bool ValidateProgression(JToken token)
    {
        JArray rows = token as JArray;
        if (rows == null || rows.Count == 0) return false;
        int previousLevel = 0;
        double previousCatches = -1.0;
        foreach (JToken rowToken in rows)
        {
            JObject row = rowToken as JObject;
            if (row == null || !IsNumber(row["level"]) || !IsNumber(row["catches"]) || !IsNumber(row["mutationLuck"])) return false;
            int level = (int)ReadNumber(row["level"]);
            double catches = ReadNumber(row["catches"]);
            double luck = ReadNumber(row["mutationLuck"]);
            if (level <= previousLevel || catches < previousCatches || catches < 0.0 || luck < 0.0) return false;
            previousLevel = level;
            previousCatches = catches;
        }
        return true;
    }

    private double ReadNumber(JToken token)
    {
        return token == null ? 0.0 : (double)token;
    }

    private bool IsNumber(JToken token)
    {
        return token != null && (token.Type == JTokenType.Integer || token.Type == JTokenType.Float);
    }

    private bool IsNonEmptyArray(JToken token)
    {
        JArray array = token as JArray;
        return array != null && array.Count > 0;
    }

    private bool SetDefault(JObject obj, string key, object value)
    {
        if (obj[key] != null) return false;
        obj[key] = value is JToken ? (JToken)value : JToken.FromObject(value);
        return true;
    }
}
