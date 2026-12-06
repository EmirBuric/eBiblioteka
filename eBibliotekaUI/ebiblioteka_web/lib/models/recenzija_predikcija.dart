import 'package:json_annotation/json_annotation.dart';

part 'recenzija_predikcija.g.dart';

@JsonSerializable()
class RecenzijaPredikcija {
  int? recenzijaId;
  bool preporucenoOdobrenje;
  double vjerovatnocaOdobrenja;
  double score;

  RecenzijaPredikcija({
    this.recenzijaId,
    this.preporucenoOdobrenje = false,
    this.vjerovatnocaOdobrenja = 0.0,
    this.score = 0.0,
  });

  factory RecenzijaPredikcija.fromJson(Map<String, dynamic> json) =>
      _$RecenzijaPredikcijaFromJson(json);

  Map<String, dynamic> toJson() => _$RecenzijaPredikcijaToJson(this);
}
