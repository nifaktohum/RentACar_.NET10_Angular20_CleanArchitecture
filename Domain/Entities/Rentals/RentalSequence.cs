using Domain.Exceptions;


// yıl bazlı sıralı kiralama numarası üretmek için sayaç tutan bir domain
namespace Domain.Entities.Rentals;

// Kiralama numaraları için yıl bazlı sıra sayacı tutan domain entity'si.
public sealed class RentalSequence
{
  // Sayacın ait olduğu yıl (örneğin 2026); dışarıdan doğrudan değiştirilemez.
  public int Year { get; private set; }

  // O yıl için üretilen en son sıra numarası; dışarıdan doğrudan değiştirilemez.
  public int LastNumber { get; private set; }

  // EF Core'un veritabanından okurken nesneyi örnekleyebilmesi için parametresiz constructor.
  private RentalSequence() { }

  // Belirli bir yıl için yeni sayaç başlatan constructor.
  public RentalSequence(int year)
  {
    // Mantıksız yıl değerlerini (örneğin 1999 veya 2150) engeller.
    if (year < 2000 || year > 2100)
      throw new DomainValidationException("Geçersiz yıl!");

    // Yıl bilgisini set eder.
    Year = year;

    // Yeni yılın ilk numarası üretilmeden önce sayacı 0'dan başlatır.
    LastNumber = 0;
  }

  // Sıradaki kiralama sıra numarasını üretip döndüren domain metodu.
  public int GetNextNumber()
  {
    // Son üretilen numarayı 1 artırır (0 -> 1, 1 -> 2...).
    LastNumber++;

    // Güncel sıra numarasını caller'a (handler/servis/repository) döner.
    return LastNumber;
  }
}