using System;
using System.Collections.Generic;
using System.Web.Mvc;
namespace POS.Models {
 public class InvoiceReprintPage {
  public string FromDate {get;set;} public string ToDate {get;set;} public string Store {get;set;} public int Pos {get;set;}
  public string MinAmount {get;set;} public string MaxAmount {get;set;} public string PaymentMode {get;set;}
  public bool IsAdmin {get;set;} public bool Approved {get;set;} public string Error {get;set;}
  public int Page {get;set;} public int Total {get;set;} public int PageCount {get{return Math.Max(1,(Total+49)/50);}}
  public List<SelectListItem> Stores {get;set;} = new List<SelectListItem>();
  public List<InvoiceReprintRow> Invoices {get;set;} = new List<InvoiceReprintRow>();
 }
 public class InvoiceReprintRow {
  public int Id {get;set;} public int InvoiceNo {get;set;} public string Store {get;set;} public int Pos {get;set;}
  public DateTime InvoiceDate {get;set;} public string InvoiceTime {get;set;} public string Cashier {get;set;}
  public decimal Amount {get;set;} public string PaymentMode {get;set;} public bool Cancelled {get;set;}
 }
}
